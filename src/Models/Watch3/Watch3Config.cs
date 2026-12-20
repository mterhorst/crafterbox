using System.Text.Json.Serialization;

namespace CrafterBox.Models.Watch3
{
    [JsonNamingPolicy(JsonKnownNamingPolicy.Unspecified)]
    public sealed record Watch3ConfigRoot
    {
        public Watch3Config Watch3 { get; set; } = new();
    }

    [JsonNamingPolicy(JsonKnownNamingPolicy.Unspecified)]
    public sealed record Watch3Config
    {
        public ObsConfig ObsConfig { get; set; } = new();
        public string SavedRecordingsPath { get; set; } = string.Empty;
        public int StorageLimitGB { get; set; }
    }

    [JsonNamingPolicy(JsonKnownNamingPolicy.Unspecified)]
    public sealed record ObsConfig
    {
        public string Directory { get; set; } = string.Empty;
        public string ExeName { get; set; } = string.Empty;
    }
}
