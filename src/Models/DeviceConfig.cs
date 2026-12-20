using System.Text.Json.Serialization;

namespace CrafterBox.Models
{
    [JsonNamingPolicy(JsonKnownNamingPolicy.Unspecified)]
    public sealed record DeviceConfigRoot
    {
        public DeviceConfig Device { get; set; } = new();
    }

    [JsonNamingPolicy(JsonKnownNamingPolicy.Unspecified)]
    public sealed record DeviceConfig
    {
        public string HostedHost { get; set; } = string.Empty;
        public string ClientHost { get; set; } = string.Empty;
        public string BrowserExecutable { get; set; } = string.Empty;
        public bool Headless { get; set; } = false;
        public string GithubRepository { get; set; } = string.Empty;

        public EntraIdConfig EntraId { get; set; } = new EntraIdConfig();
    }

    [JsonNamingPolicy(JsonKnownNamingPolicy.Unspecified)]
    public record EntraIdConfig
    {
        public string TenantId { get; set; } = string.Empty;
        public string ClientId { get; set; } = string.Empty;
        public string ClientSecret { get; set; } = string.Empty;
        public string Scope { get; set; } = string.Empty;
    }
}
