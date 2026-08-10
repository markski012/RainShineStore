using Aspire.Hosting.Lifecycle;

namespace RainShineStore.AppHost
{
    internal static class Extensions
    {
        public static IDistributedApplicationBuilder AddForwardedHeaders(this IDistributedApplicationBuilder builder)
        {
#pragma warning disable CS0618
            builder.Services.TryAddLifecycleHook<AddForwardHeadersHook>();
#pragma warning restore CS0618
            return builder;
        }

#pragma warning disable CS0618
        private class AddForwardHeadersHook : IDistributedApplicationLifecycleHook
#pragma warning restore CS0618
        {
            public Task BeforeStartAsync(DistributedApplicationModel appModel, CancellationToken cancellationToken = default)
            {
                foreach (var p in appModel.GetProjectResources())
                    p.Annotations.Add(new EnvironmentCallbackAnnotation(ctx =>
                        ctx.EnvironmentVariables["ASPNETCORE_FORWARDEDHEADERS_ENABLED"] = "true"));
                return Task.CompletedTask;
            }
        }
    }
}
