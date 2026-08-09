using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text.Json;

namespace RainShineStore.ServiceDefaults
{
    public static class AuthenticationExtensions
    {
        public static IServiceCollection AddDefaultAuthentication(this IHostApplicationBuilder builder)
        {
            var services = builder.Services;
            var configuration = builder.Configuration;

            var identityUrl = ResolveIdentityUrl(configuration);
            var audiences = ResolveAudiences(configuration);

            if (string.IsNullOrWhiteSpace(identityUrl) || audiences.Count is 0)
            {
                return services;
            }

            JsonWebTokenHandler.DefaultInboundClaimTypeMap.Remove("sub");

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.Authority = identityUrl;
                    options.RequireHttpsMetadata = false;
                    options.Audience = audiences[0];
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        NameClaimType = "name",
                        RoleClaimType = "role",
                        ValidateAudience = true,
                        ValidAudiences = audiences,
                    };

                    options.TokenValidationParameters.ValidIssuers = BuildValidIssuers(identityUrl);
                    options.Events = new JwtBearerEvents
                    {
                        OnTokenValidated = context =>
                        {
                            AddMappedClaim(context.Principal, "sub", ClaimTypes.NameIdentifier);
                            AddMappedClaim(context.Principal, "name", ClaimTypes.Name);
                            AddMappedClaim(context.Principal, "role", ClaimTypes.Role);
                            return Task.CompletedTask;
                        },
                    };
                });

            services.AddAuthorization();

            return services;
        }

        public static IServiceCollection AddDefaultOpenIdConnectAuthentication(
            this IHostApplicationBuilder builder,
            string clientId,
            string clientSecret,
            IEnumerable<string> scopes,
            string? cookieName = null,
            string loginPath = "/login",
            string logoutPath = "/logout",
            string accessDeniedPath = "/access-denied",
            string callbackPath = "/signin-oidc",
            string signedOutCallbackPath = "/signout-callback-oidc")
        {
            var services = builder.Services;
            var identityUrl = ResolveIdentityUrl(builder.Configuration) ?? "http://identity-api";
            var identityInternalUrl = builder.Configuration["Identity:InternalUrl"];

            services.AddAuthorization();
            services.AddAuthentication(options =>
            {
                options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
            })
                .AddCookie(options =>
                {
                    options.LoginPath = loginPath;
                    options.LogoutPath = logoutPath;
                    options.AccessDeniedPath = accessDeniedPath;
                    options.ExpireTimeSpan = TimeSpan.FromHours(8);
                    options.SlidingExpiration = true;

                    if (!string.IsNullOrWhiteSpace(cookieName))
                    {
                        options.Cookie.Name = cookieName;
                    }
                })
                .AddOpenIdConnect(options =>
                {
                    options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                    options.Authority = identityUrl;
                    options.ClientId = clientId;
                    options.ClientSecret = clientSecret;
                    options.ResponseType = "code";
                    options.UsePkce = true;
                    options.SaveTokens = true;
                    options.GetClaimsFromUserInfoEndpoint = true;
                    options.RequireHttpsMetadata = false;
                    options.CallbackPath = callbackPath;
                    options.SignedOutCallbackPath = signedOutCallbackPath;
                    options.PushedAuthorizationBehavior = PushedAuthorizationBehavior.Disable;

                    options.Scope.Clear();
                    options.Scope.Add("openid");
                    options.Scope.Add("profile");
                    options.Scope.Add("email");

                    foreach (var scope in scopes.Where(static scope => !string.IsNullOrWhiteSpace(scope)).Distinct(StringComparer.Ordinal))
                    {
                        options.Scope.Add(scope);
                    }

                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        NameClaimType = "name",
                        RoleClaimType = "role",
                    };

                    // Route server-to-server OIDC backchannel calls (discovery, token exchange, userinfo)
                    // to an internal URL so they don't traverse the public internet or hit hairpin NAT.
                    // X-Forwarded headers are injected so OpenIddict emits correct public issuer URLs.
                    if (!string.IsNullOrEmpty(identityInternalUrl))
                    {
                        var discoveryClient = new HttpClient();
                        discoveryClient.DefaultRequestHeaders.TryAddWithoutValidation("X-Forwarded-Proto", "https");
                        discoveryClient.DefaultRequestHeaders.TryAddWithoutValidation("X-Forwarded-Host", new Uri(identityUrl).Host);
                        options.ConfigurationManager = new ConfigurationManager<OpenIdConnectConfiguration>(
                            $"{identityInternalUrl.TrimEnd('/')}/.well-known/openid-configuration",
                            new OpenIdConnectConfigurationRetriever(),
                            new HttpDocumentRetriever(discoveryClient) { RequireHttps = false }
                        );
                        options.TokenValidationParameters.ValidIssuer = identityUrl;
                        options.BackchannelHttpHandler = new InternalIdentityHandler(identityUrl, identityInternalUrl);
                    }
                    else if (builder.Environment.IsDevelopment())
                    {
                        // Skip TLS cert validation for local self-signed certs in development.
                        options.BackchannelHttpHandler = new HttpClientHandler
                        {
                            ServerCertificateCustomValidationCallback =
                                HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
                        };
                    }

                    options.Events = new OpenIdConnectEvents
                    {
                        OnRemoteFailure = ctx =>
                        {
                            var reason = ctx.Failure?.Message ?? "Authentication service unavailable";
                            ctx.Response.Redirect("/auth-error?reason=" + Uri.EscapeDataString(reason));
                            ctx.HandleResponse();
                            return Task.CompletedTask;
                        },
                        OnAccessDenied = ctx =>
                        {
                            ctx.Response.Redirect("/auth-error?reason=access_denied");
                            ctx.HandleResponse();
                            return Task.CompletedTask;
                        },
                        OnUserInformationReceived = context =>
                        {
                            if (context.User.RootElement.TryGetProperty("role", out var rolesElement))
                            {
                                if (rolesElement.ValueKind == JsonValueKind.String)
                                {
                                    AddRoleClaim(context.Principal, rolesElement.GetString());
                                }
                                else if (rolesElement.ValueKind == JsonValueKind.Array)
                                {
                                    foreach (var roleElement in rolesElement.EnumerateArray())
                                    {
                                        AddRoleClaim(context.Principal, roleElement.GetString());
                                    }
                                }
                            }

                            return Task.CompletedTask;
                        },
                    };
                });

            return services;
        }

        private static string? ResolveIdentityUrl(IConfiguration configuration)
            => configuration["Identity:BaseUrl"]
                ?? configuration["Identity:Url"]
                ?? configuration["IdentityUrl"];

        private static IReadOnlyList<string> ResolveAudiences(IConfiguration configuration)
        {
            var audiences = new List<string>();

            var audience = configuration["Identity:Audience"];
            if (!string.IsNullOrWhiteSpace(audience))
            {
                audiences.Add(audience);
            }

            foreach (var value in configuration.GetSection("Identity:Audiences").GetChildren().Select(static section => section.Value))
            {
                if (!string.IsNullOrWhiteSpace(value))
                {
                    audiences.Add(value);
                }
            }

            return audiences.Distinct(StringComparer.Ordinal).ToArray();
        }

        private static string[] BuildValidIssuers(string identityUrl)
        {
            var issuer = identityUrl.TrimEnd('/');
            var issuers = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            issuer,
            issuer + "/",
        };

#if DEBUG
            var androidIssuer = issuer.Replace("localhost", "10.0.2.2", StringComparison.OrdinalIgnoreCase);
            issuers.Add(androidIssuer);
            issuers.Add(androidIssuer + "/");
#endif

            return issuers.ToArray();
        }

        private static void AddRoleClaim(ClaimsPrincipal? principal, string? role)
        {
            if (principal?.Identity is not ClaimsIdentity identity || string.IsNullOrWhiteSpace(role))
            {
                return;
            }

            AddClaimIfMissing(identity, identity.RoleClaimType, role);

            if (!string.Equals(identity.RoleClaimType, ClaimTypes.Role, StringComparison.Ordinal))
            {
                AddClaimIfMissing(identity, ClaimTypes.Role, role);
            }
        }

        private static void AddMappedClaim(ClaimsPrincipal? principal, string sourceType, string targetType)
        {
            if (principal?.Identity is not ClaimsIdentity identity)
            {
                return;
            }

            foreach (var claim in principal.FindAll(sourceType).ToList())
            {
                AddClaimIfMissing(identity, targetType, claim.Value);
            }
        }

        private static void AddClaimIfMissing(ClaimsIdentity identity, string claimType, string value)
        {
            // Snapshot claims before checking to avoid InvalidOperationException if the
            // underlying collection is modified concurrently during JWT token validation.
            var snapshot = identity.Claims.ToList();
            if (!snapshot.Any(existing =>
                    existing.Type == claimType &&
                    string.Equals(existing.Value, value, StringComparison.Ordinal)))
            {
                identity.AddClaim(new Claim(claimType, value));
            }
        }
    }

    /// <summary>
    /// Routes OIDC backchannel token/userinfo calls to an internal URL instead of the public
    /// authority, injecting X-Forwarded headers so OpenIddict returns correct public issuer URLs.
    /// </summary>
    sealed class InternalIdentityHandler : DelegatingHandler
    {
        private readonly string _publicBase;
        private readonly string _internalBase;

        public InternalIdentityHandler(string publicBase, string internalBase)
            : base(new HttpClientHandler())
        {
            _publicBase = publicBase;
            _internalBase = internalBase;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.RequestUri is { } uri && uri.AbsoluteUri.StartsWith(_publicBase, StringComparison.OrdinalIgnoreCase))
            {
                var relativePath = uri.AbsoluteUri[_publicBase.Length..].TrimStart('/');
                request.RequestUri = new Uri($"{_internalBase.TrimEnd('/')}/{relativePath}");
                request.Headers.TryAddWithoutValidation("X-Forwarded-Proto", new Uri(_publicBase).Scheme);
                request.Headers.TryAddWithoutValidation("X-Forwarded-Host", new Uri(_publicBase).Host);
            }
            return base.SendAsync(request, ct);
        }
    }
}
