using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;
using RainShineStore.IdentityService.Api.Data;
using RainShineStore.IdentityService.Api.HealthChecks;
using RainShineStore.IdentityService.Api.Models;
using RainShineStore.IdentityService.Api.Services;
using RainShineStore.IdentityService.Api.Workers;
using System.Security.Cryptography.X509Certificates;

namespace RainShineStore.IdentityService.Api.Extensions;

public static class Extensions
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        // ── Database ─────────────────────────────────────────────────────────
        builder.Services.AddDbContext<ApplicationDbContext>(options =>
        {
            options.UseSqlServer(builder.Configuration.GetConnectionString("identitydb"));
            // Registers OpenIddict's own entity sets (applications, scopes, tokens,
            // authorizations) on top of the ASP.NET Core Identity schema.
            options.UseOpenIddict();
        });
        builder.EnrichSqlServerDbContext<ApplicationDbContext>();

        builder.Services.AddHealthChecks()
            .AddDbContextCheck<ApplicationDbContext>("database", tags: ["ready"]);

        // ── Data Protection (keys shared across instances via the identity DB) ─
        builder.Services.AddDataProtection()
            .PersistKeysToDbContext<ApplicationDbContext>()
            .SetApplicationName("RainShineStore.Identity");

        // ── Realms (multi-tenant configuration, mirrors Keycloak realm concept) ─
        builder.Services.Configure<RealmOptions>(
            builder.Configuration.GetSection(RealmOptions.SectionName));

        // ── ASP.NET Core Identity ───────────────────────────────────────────────
        builder.Services
            .AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.Password.RequiredLength = 6;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.SignIn.RequireConfirmedEmail = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders()
            .AddClaimsPrincipalFactory<CustomClaimsPrincipalFactory>();

        builder.Services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/Account/Login";
            options.LogoutPath = "/Account/Logout";
            options.AccessDeniedPath = "/Account/AccessDenied";
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.SlidingExpiration = true;
        });

        // Optional Google external login — only wired up if configured.
        var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
        var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
        if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
        {
            builder.Services.AddAuthentication()
                .AddGoogle(options =>
                {
                    options.SignInScheme = IdentityConstants.ExternalScheme;
                    options.ClientId = googleClientId;
                    options.ClientSecret = googleClientSecret;
                });
        }

        // ── OpenIddict — SSO / OIDC server ──────────────────────────────────────
        builder.Services.AddOpenIddict()
            .AddCore(options =>
            {
                options.UseEntityFrameworkCore().UseDbContext<ApplicationDbContext>();
            })
            .AddServer(options =>
            {
                options.SetAuthorizationEndpointUris("/connect/authorize")
                       .SetTokenEndpointUris("/connect/token")
                       .SetUserInfoEndpointUris("/connect/userinfo")
                       .SetEndSessionEndpointUris("/connect/logout")
                       .SetIntrospectionEndpointUris("/connect/introspect")
                       .SetRevocationEndpointUris("/connect/revoke");

                options.AllowAuthorizationCodeFlow().RequireProofKeyForCodeExchange();
                options.AllowRefreshTokenFlow();
                options.AllowClientCredentialsFlow();

                options.RegisterScopes(
                    OpenIddictConstants.Scopes.OpenId,
                    OpenIddictConstants.Scopes.Profile,
                    OpenIddictConstants.Scopes.Email,
                    OpenIddictConstants.Scopes.OfflineAccess,
                    "orders", "basket", "webhooks", "catalog", "admin", "delivery", "search", "roles");

                // Only the authorization and userinfo endpoints have a corresponding
                // Razor Page (Pages/Connect/*) — token/end-session/introspection/revocation
                // are handled internally by OpenIddict without app intervention.
                var aspNetCoreBuilder = options.UseAspNetCore()
                       .EnableAuthorizationEndpointPassthrough()
                       .EnableUserInfoEndpointPassthrough()
                       .EnableStatusCodePagesIntegration();

                if (builder.Environment.IsDevelopment())
                {
                    // This solution defaults to plain HTTP endpoints for local Aspire
                    // runs (see AppHost's ShouldUseHttpForEndpoints), so relax OpenIddict's
                    // HTTPS-only requirement outside of production.
                    aspNetCoreBuilder.DisableTransportSecurityRequirement();
                }

                if (builder.Environment.IsDevelopment())
                {
                    options.AddDevelopmentEncryptionCertificate()
                           .AddDevelopmentSigningCertificate();
                }
                else
                {
                    var secretRoot = builder.Configuration["Certificates:SecretRoot"]
                        ?? Path.Combine(
                            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                            "RainShineStore", "secrets");

                    var signingCertPath = Path.Combine(secretRoot, "oidc-signing.crt");
                    var signingKeyPath = Path.Combine(secretRoot, "oidc-signing.key");
                    var encryptionCertPath = Path.Combine(secretRoot, "oidc-encryption.crt");
                    var encryptionKeyPath = Path.Combine(secretRoot, "oidc-encryption.key");

                    var missing = new[] { signingCertPath, signingKeyPath, encryptionCertPath, encryptionKeyPath }
                        .Where(path => !File.Exists(path))
                        .ToArray();

                    if (missing.Length > 0)
                    {
                        throw new InvalidOperationException(
                            $"Production OIDC certificate files are missing: {string.Join(", ", missing)}");
                    }

                    var signingCert = X509Certificate2.CreateFromPem(File.ReadAllText(signingCertPath), File.ReadAllText(signingKeyPath));
                    var encryptionCert = X509Certificate2.CreateFromPem(File.ReadAllText(encryptionCertPath), File.ReadAllText(encryptionKeyPath));

                    options.AddSigningCertificate(signingCert);
                    options.AddEncryptionCertificate(encryptionCert);
                }
            })
            .AddValidation(options =>
            {
                options.UseLocalServer();
                options.UseAspNetCore();
            });

        builder.Services.AddScoped<OpenIddictClaimsPrincipalFactory>();
        builder.Services.AddScoped<IAuditLogger, AuditLogger>();
        builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
        builder.Services.AddHttpClient("recaptcha");
        builder.Services.AddScoped<RecaptchaService>();

        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin", "SuperAdmin"));
        });

        builder.Services.AddRazorPages();

        // ── Seeding / background workers ────────────────────────────────────────
        builder.Services.AddSingleton<SeedingHealthCheck>();
        builder.Services.AddHealthChecks()
            .AddCheck<SeedingHealthCheck>("identity-seed", tags: ["ready"]);
        builder.Services.AddHostedService<OpenIddictSeedWorker>();
        builder.Services.AddHostedService<OpenIddictTokenCleanupWorker>();
    }
}
