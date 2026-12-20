using System.Text.Json.Serialization;

namespace CrafterBox.Models.Kitronik
{
    [JsonNamingPolicy(JsonKnownNamingPolicy.Unspecified)]
    public sealed record KitronikConfigRoot
    {
        public KitronikConfig Kitronik { get; set; } = new();
    }

    [JsonNamingPolicy(JsonKnownNamingPolicy.Unspecified)]
    public sealed record KitronikConfig
    {
        public bool EnableIngest { get; set; } = true;

        public int MaxReadings { get; set; } = 1500;

        public int MaxDaysSnapshots { get; set; } = 366;
    }
}
