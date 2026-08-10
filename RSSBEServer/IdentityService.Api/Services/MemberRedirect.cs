namespace RainShineStore.IdentityService.Api.Services
{
    /// <summary>
    /// Resolves the default post-login landing page for subscriber/member accounts
    /// (as opposed to administrators, who stay within the Identity Service's own
    /// Admin UI). Members always land on the RainShineStore storefront unless a
    /// specific local ReturnUrl (e.g. an OIDC authorize round-trip) was requested.
    /// </summary>
    public static class MemberRedirect
    {
        public static string GetStorefrontUrl(IConfiguration configuration)
            => configuration["Clients:WebApp:BaseUrl"]
               ?? configuration["Clients:WebApp:BaseUrlHttps"]
               ?? "/";
    }
}
