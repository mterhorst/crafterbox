using CrafterBox.Services;
using System.Text.Json.Serialization;

namespace CrafterBox.Models.Inky
{
    [JsonNamingPolicy(JsonKnownNamingPolicy.Unspecified)]
    public sealed record InkyConfigRoot
    {
        public InkyConfig Inky { get; set; } = new();
    }

    [JsonNamingPolicy(JsonKnownNamingPolicy.Unspecified)]
    public sealed record InkyConfig
    {
        public string ImageLocation { get; set; } = AppContext.BaseDirectory;
        public string ActiveImage { get; set; } = string.Empty;
        public string ActivePreset { get; set; } = InkyService.DefaultPresetName;
        public List<InkyPresetConfig> Presets { get; set; } = [];
        public InkyAzMapsConfig AzMapsConfig { get; set; } = new InkyAzMapsConfig();
    }

    [JsonNamingPolicy(JsonKnownNamingPolicy.Unspecified)]
    public sealed record InkyPresetConfig
    {
        public string Name { get; set; } = string.Empty;
        public List<string> Images { get; set; } = [];
        public InkySceneConfig Scene { get; set; } = new();
        public InkyRotationConfig ImageRotation { get; set; } = new();
    }

    [JsonNamingPolicy(JsonKnownNamingPolicy.Unspecified)]
    public sealed record InkySceneConfig
    {
        public bool Enabled { get; set; } = false;
        public string SceneName { get; set; } = "basic.html";
        public TimeOnly StartTime { get; set; } = new TimeOnly(6, 0, 0, 0, 0);
        public TimeSpan Duration { get; set; } = TimeSpan.Zero;
    }

    [JsonNamingPolicy(JsonKnownNamingPolicy.Unspecified)]
    public sealed record InkyRotationConfig
    {
        public bool Enabled { get; set; } = false;
        public TimeOnly StartTime { get; set; } = new TimeOnly(6, 0, 0, 0, 0);
        public TimeSpan RotationInterval { get; set; } = TimeSpan.FromHours(1);
        public bool IsRotationRandom { get; set; } = false;
    }

    [JsonNamingPolicy(JsonKnownNamingPolicy.Unspecified)]
    public sealed record InkyAzMapsConfig
    {
        public string ApiKey { get; set; } = string.Empty;
        public string Language { get; set; } = "nl-NL";
        public double Latitude { get; set; } = 0.0;
        public double Longitude { get; set; } = 0.0;
    }
}
