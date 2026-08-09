using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Net;

namespace RainShineStore.ServiceDefaults
{
    public static class ForwardedHeadersExtensions
    {
        public static IHostApplicationBuilder AddLocalProxyForwardedHeaders(
            this IHostApplicationBuilder builder,
            params string[] allowedHosts)
        {
            builder.Services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders =
                    ForwardedHeaders.XForwardedFor |
                    ForwardedHeaders.XForwardedProto |
                    ForwardedHeaders.XForwardedHost;
                options.ForwardLimit = 1;

                options.KnownIPNetworks.Clear();
                options.KnownProxies.Clear();
                options.KnownProxies.Add(IPAddress.Loopback);
                options.KnownProxies.Add(IPAddress.IPv6Loopback);

                options.AllowedHosts.Clear();
                foreach (var host in allowedHosts.Where(static host => !string.IsNullOrWhiteSpace(host)))
                {
                    options.AllowedHosts.Add(host);
                }
            });

            return builder;
        }

        public static WebApplication UseLocalProxyForwardedHeaders(this WebApplication app)
        {
            if (!app.Environment.IsDevelopment())
            {
                app.UseForwardedHeaders();
            }

            return app;
        }
    }
}
