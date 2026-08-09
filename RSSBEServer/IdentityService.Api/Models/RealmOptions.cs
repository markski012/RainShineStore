namespace RainShineStore.IdentityService.Api.Models
{
    public class RealmOptions
    {
        public const string SectionName = "Realms";
        public Dictionary<string, RealmConfig> Realms { get; set; } = new();
    }

    public class RealmConfig
    {
        public string DisplayName { get; set; } = string.Empty;
        public List<string> Audiences { get; set; } = new();
    }
}
