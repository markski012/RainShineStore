using Microsoft.AspNetCore.Identity;
using OpenIddict.Abstractions;
using RainShineStore.IdentityService.Api.HealthChecks;
using RainShineStore.IdentityService.Api.Models;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace RainShineStore.IdentityService.Api.Workers
{
    /// <summary>
    /// Seeds OpenIddict scopes, clients and default users/roles. Runs in the background
    /// so it does NOT block Kestrel startup (and therefore the OIDC discovery endpoint).
    /// </summary>
    public class OpenIddictSeedWorker(
        IServiceProvider serviceProvider,
        IConfiguration configuration,
        SeedingHealthCheck seedingHealthCheck,
        ILogger<OpenIddictSeedWorker> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Seeding is performed synchronously at startup in Program.cs so that redirect
            // URIs are always current before Kestrel accepts the first request.
            // This background worker acts as a fallback in case startup seeding failed.
            if (seedingHealthCheck.IsSeeded)
            {
                logger.LogDebug("OpenIddict seed already completed at startup — background worker skipping.");
                return;
            }

            const int maxAttempts = 12;
            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    await using var scope = serviceProvider.CreateAsyncScope();
                    await SeedAllAsync(scope, configuration, stoppingToken);

                    seedingHealthCheck.MarkSeeded();
                    logger.LogInformation("OpenIddict seed completed (background fallback).");
                    return;
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    var delay = TimeSpan.FromSeconds(Math.Min(5 * attempt, 30));
                    logger.LogWarning(ex,
                        "OpenIddict seed attempt {Attempt}/{Max} failed. Retrying in {Delay}s…",
                        attempt, maxAttempts, delay.TotalSeconds);

                    if (attempt == maxAttempts)
                    {
                        logger.LogError(ex, "OpenIddict seed failed after {Max} attempts. The service will continue without seed data.", maxAttempts);
                        seedingHealthCheck.MarkFailed();
                        return;
                    }

                    await Task.Delay(delay, stoppingToken);
                }
            }
        }

        // ── Seed entry point (called from startup and as background fallback) ──────

        internal static async Task SeedAllAsync(
            AsyncServiceScope scope,
            IConfiguration configuration,
            CancellationToken ct)
        {
            await SeedRolesAsync(scope, ct);
            await SeedScopesAsync(scope, ct);
            await SeedClientsAsync(scope, configuration, ct);

            var environment = scope.ServiceProvider.GetRequiredService<IHostEnvironment>();
            if (environment.IsDevelopment())
            {
                await SeedUsersAsync(scope, ct);
            }
        }

        internal static async Task SeedRolesAsync(AsyncServiceScope scope, CancellationToken ct)
        {
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            foreach (var roleName in new[] { "Admin", "SuperAdmin", "InventoryManager", "OrderManager", "User", "Driver", "Delivery" })
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                    await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        // ── Scopes ────────────────────────────────────────────────────────────────

        internal static async Task SeedScopesAsync(AsyncServiceScope scope, CancellationToken ct)
        {
            var manager = scope.ServiceProvider.GetRequiredService<IOpenIddictScopeManager>();

            var scopes = new[]
            {
            new OpenIddictScopeDescriptor { Name = Scopes.OpenId,        DisplayName = "OpenID" },
            new OpenIddictScopeDescriptor { Name = Scopes.Profile,       DisplayName = "Profile" },
            new OpenIddictScopeDescriptor { Name = Scopes.Email,         DisplayName = "Email" },
            new OpenIddictScopeDescriptor { Name = Scopes.OfflineAccess, DisplayName = "Offline access" },
            new OpenIddictScopeDescriptor
            {
                Name        = "orders",
                DisplayName = "Orders API",
                Resources   = { "ordering-api" },
            },
            new OpenIddictScopeDescriptor
            {
                Name        = "basket",
                DisplayName = "Basket API",
                Resources   = { "basket-api" },
            },
            new OpenIddictScopeDescriptor
            {
                Name        = "webhooks",
                DisplayName = "Webhooks API",
                Resources   = { "webhooks-api" },
            },
            new OpenIddictScopeDescriptor
            {
                Name        = "catalog",
                DisplayName = "Catalog API",
                Resources   = { "catalog-api" },
            },
            new OpenIddictScopeDescriptor
            {
                Name        = "admin",
                DisplayName = "Admin API",
                Resources   = { "admin-api" },
            },
            new OpenIddictScopeDescriptor
            {
                Name        = "delivery",
                DisplayName = "Delivery API",
                Resources   = { "delivery-api" },
            },
            new OpenIddictScopeDescriptor
            {
                Name        = "search",
                DisplayName = "Search API",
                Resources   = { "search-api" },
            },
            new OpenIddictScopeDescriptor
            {
                Name        = "roles",
                DisplayName = "User roles",
            },
        };

            foreach (var descriptor in scopes)
            {
                var existing = await manager.FindByNameAsync(descriptor.Name!, ct);
                if (existing is null)
                    await manager.CreateAsync(descriptor, ct);
                else
                    await manager.UpdateAsync(existing, descriptor, ct);
            }
        }

        // ── Clients ───────────────────────────────────────────────────────────────

        internal static async Task SeedClientsAsync(AsyncServiceScope scope, IConfiguration configuration, CancellationToken ct)
        {
            var manager = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();

            var webAppBaseUrl = configuration["Clients:WebApp:BaseUrl"] ?? "http://localhost:5016";
            var webAppBaseUrlHttps = configuration["Clients:WebApp:BaseUrlHttps"] ?? "https://localhost:7263";
            var frontendBaseUrl = configuration["Clients:Frontend:BaseUrl"] ?? "http://localhost:3000";
            var adminWebBaseUrl = configuration["Clients:AdminWeb:BaseUrl"] ?? "http://localhost:5005";
            var adminWebBaseUrlHttps = configuration["Clients:AdminWeb:BaseUrlHttps"] ?? "https://localhost:7188";
            var driverWebBaseUrl = configuration["Clients:DriverWeb:BaseUrl"] ?? "http://localhost:5006";
            var driverWebBaseUrlHttps = configuration["Clients:DriverWeb:BaseUrlHttps"] ?? "https://localhost:7010";
            var webhooksClientBaseUrl = configuration["Clients:WebhooksClient:BaseUrl"] ?? "http://localhost:7390";
            var webhooksClientBaseUrlHttps = configuration["Clients:WebhooksClient:BaseUrlHttps"] ?? "https://localhost:7610";
            var environment = scope.ServiceProvider.GetRequiredService<IHostEnvironment>();
            var webAppClientSecret = configuration["Clients:WebApp:ClientSecret"];

            if (string.IsNullOrWhiteSpace(webAppClientSecret))
            {
                if (!environment.IsDevelopment())
                {
                    throw new InvalidOperationException(
                        "Configure Clients:WebApp:ClientSecret before starting IdentityService in production.");
                }

                webAppClientSecret = "secret";
            }

            // ── webapp ────────────────────────────────────────────────────────────
            var webAppDescriptor = new OpenIddictApplicationDescriptor
            {
                ClientId = "webapp",
                ClientSecret = webAppClientSecret,
                ClientType = ClientTypes.Confidential,
                DisplayName = "WebApp Client",
                ConsentType = ConsentTypes.Implicit,
                Requirements = { Requirements.Features.ProofKeyForCodeExchange },
            };
            webAppDescriptor.Permissions.UnionWith(new[]
            {
            Permissions.Endpoints.Authorization,
            Permissions.Endpoints.EndSession,
            Permissions.Endpoints.Token,
            Permissions.GrantTypes.AuthorizationCode,
            Permissions.GrantTypes.RefreshToken,
            Permissions.ResponseTypes.Code,
            Permissions.Scopes.Profile,
            Permissions.Scopes.Email,
            Permissions.Prefixes.Scope + "orders",
            Permissions.Prefixes.Scope + "basket",
            Permissions.Prefixes.Scope + "offline_access",
        });
            foreach (var uri in new HashSet<Uri>
        {
            new($"{webAppBaseUrl}/signin-oidc"),
            new($"{webAppBaseUrlHttps}/signin-oidc"),
            new("http://localhost:5016/signin-oidc"),
            new("https://localhost:7263/signin-oidc"),
        }) webAppDescriptor.RedirectUris.Add(uri);
            foreach (var uri in new HashSet<Uri>
        {
            new($"{webAppBaseUrl}/signout-callback-oidc"),
            new($"{webAppBaseUrlHttps}/signout-callback-oidc"),
            new("http://localhost:5016/signout-callback-oidc"),
            new("https://localhost:7263/signout-callback-oidc"),
        }) webAppDescriptor.PostLogoutRedirectUris.Add(uri);
            await UpsertAsync(manager, webAppDescriptor, ct);

            // ── frontend (public, Auth Code + PKCE) ───────────────────────────────
            var frontendDescriptor = new OpenIddictApplicationDescriptor
            {
                ClientId = "frontend",
                ClientType = ClientTypes.Public,
                DisplayName = "Next.js Frontend",
                ConsentType = ConsentTypes.Implicit,
                Requirements = { Requirements.Features.ProofKeyForCodeExchange },
            };
            frontendDescriptor.Permissions.UnionWith(new[]
            {
            Permissions.Endpoints.Authorization,
            Permissions.Endpoints.EndSession,
            Permissions.Endpoints.Token,
            Permissions.GrantTypes.AuthorizationCode,
            Permissions.GrantTypes.RefreshToken,
            Permissions.ResponseTypes.Code,
            Permissions.Scopes.Profile,
            Permissions.Scopes.Email,
            Permissions.Prefixes.Scope + "orders",
            Permissions.Prefixes.Scope + "basket",
            Permissions.Prefixes.Scope + "offline_access",
            Permissions.Prefixes.Scope + "catalog",
            Permissions.Prefixes.Scope + "search",
            Permissions.Prefixes.Scope + "roles",
        });
            frontendDescriptor.RedirectUris.Add(new Uri($"http://localhost:3000/api/auth/callback/identity"));
            frontendDescriptor.RedirectUris.Add(new Uri($"https://localhost:3000/api/auth/callback/identity"));
            frontendDescriptor.RedirectUris.Add(new Uri($"{frontendBaseUrl}/api/auth/callback/identity"));
            frontendDescriptor.PostLogoutRedirectUris.Add(new Uri("http://localhost:3000"));
            frontendDescriptor.PostLogoutRedirectUris.Add(new Uri("https://localhost:3000"));
            frontendDescriptor.PostLogoutRedirectUris.Add(new Uri(frontendBaseUrl));
            await UpsertAsync(manager, frontendDescriptor, ct);

            // ── admin-web (confidential, Auth Code + PKCE + RefreshToken) ─────────
            var adminWebDescriptor = new OpenIddictApplicationDescriptor
            {
                ClientId = "admin-web",
                ClientSecret = "admin-web-secret",
                ClientType = ClientTypes.Confidential,
                DisplayName = "Admin Web",
                ConsentType = ConsentTypes.Implicit,
                Requirements = { Requirements.Features.ProofKeyForCodeExchange },
            };
            adminWebDescriptor.Permissions.UnionWith(new[]
            {
            Permissions.Endpoints.Authorization,
            Permissions.Endpoints.EndSession,
            Permissions.Endpoints.Token,
            Permissions.GrantTypes.AuthorizationCode,
            Permissions.GrantTypes.RefreshToken,
            Permissions.ResponseTypes.Code,
            Permissions.Scopes.Profile,
            Permissions.Scopes.Email,
            Permissions.Prefixes.Scope + "admin",
            Permissions.Prefixes.Scope + "roles",
            Permissions.Prefixes.Scope + "offline_access",
        });
            adminWebDescriptor.RedirectUris.Add(new Uri("http://localhost:5005/signin-oidc"));
            adminWebDescriptor.RedirectUris.Add(new Uri("https://localhost:5005/signin-oidc"));
            if (adminWebBaseUrl != "http://localhost:5005")
                adminWebDescriptor.RedirectUris.Add(new Uri($"{adminWebBaseUrl}/signin-oidc"));
            adminWebDescriptor.RedirectUris.Add(new Uri($"{adminWebBaseUrlHttps}/signin-oidc"));
            adminWebDescriptor.PostLogoutRedirectUris.Add(new Uri("http://localhost:5005/signout-callback-oidc"));
            adminWebDescriptor.PostLogoutRedirectUris.Add(new Uri("https://localhost:5005/signout-callback-oidc"));
            if (adminWebBaseUrl != "http://localhost:5005")
                adminWebDescriptor.PostLogoutRedirectUris.Add(new Uri($"{adminWebBaseUrl}/signout-callback-oidc"));
            adminWebDescriptor.PostLogoutRedirectUris.Add(new Uri($"{adminWebBaseUrlHttps}/signout-callback-oidc"));
            await UpsertAsync(manager, adminWebDescriptor, ct);

            // ── driver-web (confidential, Auth Code + PKCE + RefreshToken) ────────
            var driverWebDescriptor = new OpenIddictApplicationDescriptor
            {
                ClientId = "driver-web",
                ClientSecret = "driver-web-secret",
                ClientType = ClientTypes.Confidential,
                DisplayName = "Driver Web",
                ConsentType = ConsentTypes.Implicit,
                Requirements = { Requirements.Features.ProofKeyForCodeExchange },
            };
            driverWebDescriptor.Permissions.UnionWith(new[]
            {
            Permissions.Endpoints.Authorization,
            Permissions.Endpoints.EndSession,
            Permissions.Endpoints.Token,
            Permissions.GrantTypes.AuthorizationCode,
            Permissions.GrantTypes.RefreshToken,
            Permissions.ResponseTypes.Code,
            Permissions.Scopes.Profile,
            Permissions.Scopes.Email,
            Permissions.Prefixes.Scope + "delivery",
            Permissions.Prefixes.Scope + "roles",
            Permissions.Prefixes.Scope + "offline_access",
        });
            driverWebDescriptor.RedirectUris.Add(new Uri("http://localhost:5006/signin-oidc"));
            driverWebDescriptor.RedirectUris.Add(new Uri("https://localhost:5006/signin-oidc"));
            if (driverWebBaseUrl != "http://localhost:5006")
                driverWebDescriptor.RedirectUris.Add(new Uri($"{driverWebBaseUrl}/signin-oidc"));
            driverWebDescriptor.RedirectUris.Add(new Uri($"{driverWebBaseUrlHttps}/signin-oidc"));
            driverWebDescriptor.PostLogoutRedirectUris.Add(new Uri("http://localhost:5006/signout-callback-oidc"));
            driverWebDescriptor.PostLogoutRedirectUris.Add(new Uri("https://localhost:5006/signout-callback-oidc"));
            if (driverWebBaseUrl != "http://localhost:5006")
                driverWebDescriptor.PostLogoutRedirectUris.Add(new Uri($"{driverWebBaseUrl}/signout-callback-oidc"));
            driverWebDescriptor.PostLogoutRedirectUris.Add(new Uri($"{driverWebBaseUrlHttps}/signout-callback-oidc"));
            await UpsertAsync(manager, driverWebDescriptor, ct);

            // ── ordering-api (confidential, Client Credentials + Introspection) ───
            await UpsertAsync(manager, new OpenIddictApplicationDescriptor
            {
                ClientId = "ordering-api",
                ClientSecret = "ordering-api-secret",
                ClientType = ClientTypes.Confidential,
                DisplayName = "Ordering API",
                Permissions =
            {
                Permissions.Endpoints.Token,
                Permissions.Endpoints.Introspection,
                Permissions.GrantTypes.ClientCredentials,
                Permissions.Prefixes.Scope + "orders",
            },
            }, ct);

            // ── basket-api (confidential, Client Credentials + Introspection) ────
            await UpsertAsync(manager, new OpenIddictApplicationDescriptor
            {
                ClientId = "basket-api",
                ClientSecret = "basket-api-secret",
                ClientType = ClientTypes.Confidential,
                DisplayName = "Basket API",
                Permissions =
            {
                Permissions.Endpoints.Token,
                Permissions.Endpoints.Introspection,
                Permissions.GrantTypes.ClientCredentials,
                Permissions.Prefixes.Scope + "basket",
            },
            }, ct);

            // ── admin-api (confidential, Client Credentials + Introspection) ─────
            await UpsertAsync(manager, new OpenIddictApplicationDescriptor
            {
                ClientId = "admin-api",
                ClientSecret = "admin-api-secret",
                ClientType = ClientTypes.Confidential,
                DisplayName = "Admin API",
                Permissions =
            {
                Permissions.Endpoints.Token,
                Permissions.Endpoints.Introspection,
                Permissions.GrantTypes.ClientCredentials,
                Permissions.Prefixes.Scope + "admin",
            },
            }, ct);

            // ── delivery-api (confidential, Client Credentials + Introspection) ───
            await UpsertAsync(manager, new OpenIddictApplicationDescriptor
            {
                ClientId = "delivery-api",
                ClientSecret = "delivery-api-secret",
                ClientType = ClientTypes.Confidential,
                DisplayName = "Delivery API",
                Permissions =
            {
                Permissions.Endpoints.Token,
                Permissions.Endpoints.Introspection,
                Permissions.GrantTypes.ClientCredentials,
                Permissions.Prefixes.Scope + "delivery",
            },
            }, ct);

            // ── catalog-api (confidential, Client Credentials + Introspection) ────
            await UpsertAsync(manager, new OpenIddictApplicationDescriptor
            {
                ClientId = "catalog-api",
                ClientSecret = "catalog-api-secret",
                ClientType = ClientTypes.Confidential,
                DisplayName = "Catalog API",
                Permissions =
            {
                Permissions.Endpoints.Token,
                Permissions.Endpoints.Introspection,
                Permissions.GrantTypes.ClientCredentials,
                Permissions.Prefixes.Scope + "catalog",
            },
            }, ct);

            // ── search-api (confidential, Client Credentials + Introspection) ─────
            await UpsertAsync(manager, new OpenIddictApplicationDescriptor
            {
                ClientId = "search-api",
                ClientSecret = "search-api-secret",
                ClientType = ClientTypes.Confidential,
                DisplayName = "Search API",
                Permissions =
            {
                Permissions.Endpoints.Token,
                Permissions.Endpoints.Introspection,
                Permissions.GrantTypes.ClientCredentials,
                Permissions.Prefixes.Scope + "search",
            },
            }, ct);

            // ── webhooks-api (confidential, Client Credentials + Introspection) ───
            await UpsertAsync(manager, new OpenIddictApplicationDescriptor
            {
                ClientId = "webhooks-api",
                ClientSecret = "webhooks-api-secret",
                ClientType = ClientTypes.Confidential,
                DisplayName = "Webhooks API",
                Permissions =
            {
                Permissions.Endpoints.Token,
                Permissions.Endpoints.Introspection,
                Permissions.GrantTypes.ClientCredentials,
                Permissions.Prefixes.Scope + "webhooks",
            },
            }, ct);

            // ── webhooksclient ────────────────────────────────────────────────────
            var webhooksClientDescriptor = new OpenIddictApplicationDescriptor
            {
                ClientId = "webhooksclient",
                ClientSecret = "secret",
                ClientType = ClientTypes.Confidential,
                DisplayName = "Webhooks Client",
                ConsentType = ConsentTypes.Implicit,
                Permissions =
            {
                Permissions.Endpoints.Authorization,
                Permissions.Endpoints.EndSession,
                Permissions.Endpoints.Token,
                Permissions.GrantTypes.AuthorizationCode,
                Permissions.GrantTypes.RefreshToken,
                Permissions.ResponseTypes.Code,
                Permissions.Scopes.Profile,
                Permissions.Scopes.Email,
                Permissions.Prefixes.Scope + "webhooks",
                Permissions.Prefixes.Scope + "offline_access",
            },
                Requirements = { Requirements.Features.ProofKeyForCodeExchange },
            };
            foreach (var uri in new HashSet<Uri>
        {
            new($"{webhooksClientBaseUrl}/signin-oidc"),
            new($"{webhooksClientBaseUrlHttps}/signin-oidc"),
            new("http://localhost:7390/signin-oidc"),
            new("https://localhost:7610/signin-oidc"),
        }) webhooksClientDescriptor.RedirectUris.Add(uri);
            foreach (var uri in new HashSet<Uri>
        {
            new($"{webhooksClientBaseUrl}/signout-callback-oidc"),
            new($"{webhooksClientBaseUrlHttps}/signout-callback-oidc"),
            new("http://localhost:7390/signout-callback-oidc"),
            new("https://localhost:7610/signout-callback-oidc"),
        }) webhooksClientDescriptor.PostLogoutRedirectUris.Add(uri);
            await UpsertAsync(manager, webhooksClientDescriptor, ct);

            // ── maui (public, Auth Code + PKCE) ───────────────────────────────────
            var mauiDescriptor = new OpenIddictApplicationDescriptor
            {
                ClientId = "maui",
                DisplayName = "eRSMITS MAUI Client",
                ClientType = ClientTypes.Public,
                ConsentType = ConsentTypes.Implicit,
                Requirements = { Requirements.Features.ProofKeyForCodeExchange },
            };
            mauiDescriptor.Permissions.UnionWith(new[]
            {
            Permissions.Endpoints.Authorization,
            Permissions.Endpoints.EndSession,
            Permissions.Endpoints.Token,
            Permissions.GrantTypes.AuthorizationCode,
            Permissions.GrantTypes.RefreshToken,
            Permissions.GrantTypes.Password,
            Permissions.ResponseTypes.Code,
            Permissions.Scopes.Profile,
            Permissions.Scopes.Email,
            Permissions.Prefixes.Scope + "orders",
            Permissions.Prefixes.Scope + "basket",
            Permissions.Prefixes.Scope + "offline_access",
        });
            // Windows: loopback listener; Android/iOS: custom scheme
            mauiDescriptor.RedirectUris.Add(new Uri("http://localhost:7892/callback/"));
            mauiDescriptor.RedirectUris.Add(new Uri("rainshine://callback"));
            mauiDescriptor.PostLogoutRedirectUris.Add(new Uri("rainshine://logout"));
            await UpsertAsync(manager, mauiDescriptor, ct);

            // ── basketswaggerui ───────────────────────────────────────────────────
            await UpsertAsync(manager, new OpenIddictApplicationDescriptor
            {
                ClientId = "basketswaggerui",
                DisplayName = "Basket Swagger UI",
                ClientType = ClientTypes.Public,
                ConsentType = ConsentTypes.Implicit,
                Permissions =
            {
                Permissions.Endpoints.Authorization,
                Permissions.Endpoints.Token,
                Permissions.GrantTypes.AuthorizationCode,
                Permissions.ResponseTypes.Code,
                Permissions.Scopes.Profile,
                Permissions.Prefixes.Scope + "basket",
            },
                RedirectUris = { new Uri("http://localhost/swagger/oauth2-redirect.html"), new Uri("https://localhost/swagger/oauth2-redirect.html") },
                Requirements = { Requirements.Features.ProofKeyForCodeExchange },
            }, ct);

            // ── orderingswaggerui ─────────────────────────────────────────────────
            await UpsertAsync(manager, new OpenIddictApplicationDescriptor
            {
                ClientId = "orderingswaggerui",
                DisplayName = "Ordering Swagger UI",
                ClientType = ClientTypes.Public,
                ConsentType = ConsentTypes.Implicit,
                Permissions =
            {
                Permissions.Endpoints.Authorization,
                Permissions.Endpoints.Token,
                Permissions.GrantTypes.AuthorizationCode,
                Permissions.ResponseTypes.Code,
                Permissions.Scopes.Profile,
                Permissions.Prefixes.Scope + "orders",
            },
                RedirectUris = { new Uri("http://localhost/swagger/oauth2-redirect.html"), new Uri("https://localhost/swagger/oauth2-redirect.html") },
                Requirements = { Requirements.Features.ProofKeyForCodeExchange },
            }, ct);

            // ── webhooksswaggerui ─────────────────────────────────────────────────
            await UpsertAsync(manager, new OpenIddictApplicationDescriptor
            {
                ClientId = "webhooksswaggerui",
                DisplayName = "Webhooks Swagger UI",
                ClientType = ClientTypes.Public,
                ConsentType = ConsentTypes.Implicit,
                Permissions =
            {
                Permissions.Endpoints.Authorization,
                Permissions.Endpoints.Token,
                Permissions.GrantTypes.AuthorizationCode,
                Permissions.ResponseTypes.Code,
                Permissions.Scopes.Profile,
                Permissions.Prefixes.Scope + "webhooks",
            },
                RedirectUris = { new Uri("http://localhost/swagger/oauth2-redirect.html"), new Uri("https://localhost/swagger/oauth2-redirect.html") },
                Requirements = { Requirements.Features.ProofKeyForCodeExchange },
            }, ct);

            // ── maui-registration (confidential, Client Credentials) ──────────────
            await UpsertAsync(manager, new OpenIddictApplicationDescriptor
            {
                ClientId = "maui-registration",
                ClientSecret = "maui-reg-secret",
                ClientType = ClientTypes.Confidential,
                DisplayName = "MAUI Registration Service Account",
                Permissions =
            {
                Permissions.Endpoints.Token,
                Permissions.GrantTypes.ClientCredentials,
            },
            }, ct);
        }

        private static async Task UpsertAsync(
            IOpenIddictApplicationManager manager,
            OpenIddictApplicationDescriptor descriptor,
            CancellationToken ct,
            string realm = "ersmits")
        {
            // Persist realm in application properties so RealmMiddleware can validate
            descriptor.Properties["realm"] = System.Text.Json.JsonSerializer.SerializeToElement(realm);

            var existing = await manager.FindByClientIdAsync(descriptor.ClientId!, ct);
            if (existing is null)
                await manager.CreateAsync(descriptor, ct);
            else
                await manager.UpdateAsync(existing, descriptor, ct);
        }

        // ── Users ─────────────────────────────────────────────────────────────────

        internal static async Task SeedUsersAsync(AsyncServiceScope scope, CancellationToken ct)
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            await EnsureUserAsync(userManager,
                new ApplicationUser
                {
                    UserName = "rsmits-admin@rainshine.it",
                    Email = "rsmits-admin@rainshine.it",
                    FirstName = "Markski",
                    EmailConfirmed = true,
                    Realm = "ersmits",
                    LockoutEnabled = true,
                },
                password: "!t8M@c0yzk!",
                roles: ["Admin", "SuperAdmin"],
                ct);

            await EnsureUserAsync(userManager,
                new ApplicationUser
                {
                    UserName = "alice",
                    Email = "alice@ersmits.com",
                    FirstName = "Alice",
                    LastName = "Smith",
                    EmailConfirmed = true,
                    Realm = "ersmits",
                },
                password: "alice123",
                roles: ["Admin", "SuperAdmin"],
                ct);

            await EnsureUserAsync(userManager,
                new ApplicationUser
                {
                    UserName = "bob",
                    Email = "bob@ersmits.com",
                    FirstName = "Bob",
                    LastName = "Jones",
                    EmailConfirmed = true,
                    Realm = "ersmits",
                },
                password: "bob123",
                roles: ["User"],
                ct);

            await EnsureUserAsync(userManager,
                new ApplicationUser
                {
                    UserName = "charlie",
                    Email = "charlie@ersmits.com",
                    FirstName = "Charlie",
                    LastName = "Brown",
                    EmailConfirmed = true,
                    Realm = "ersmits",
                },
                password: "charlie123",
                roles: ["Driver"],
                ct);
        }

        private static async Task EnsureUserAsync(
            UserManager<ApplicationUser> userManager,
            ApplicationUser user,
            string password,
            IReadOnlyCollection<string> roles,
            CancellationToken ct)
        {
            var existing = await userManager.FindByNameAsync(user.UserName!);
            if (existing is not null) return;

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    $"Failed to seed user '{user.UserName}': {string.Join(", ", result.Errors.Select(e => e.Description))}");

            foreach (var role in roles)
            {
                await userManager.AddToRoleAsync(user, role);
            }
        }
    }
}
