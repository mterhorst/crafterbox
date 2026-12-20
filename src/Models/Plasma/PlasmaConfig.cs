using System.Text.Json.Serialization;

namespace CrafterBox.Models.Plasma
{
    [JsonNamingPolicy(JsonKnownNamingPolicy.Unspecified)]
    public sealed record PlasmaConfigRoot
    {
        public PlasmaConfig Plasma { get; set; } = new();
    }

    [JsonNamingPolicy(JsonKnownNamingPolicy.Unspecified)]
    public sealed record PlasmaConfig
    {
        public bool AutoStart { get; set; } = false;
        public string SPIDevicePath { get; set; } = string.Empty;
        public int NumberOfLeds { get; set; } = 0;
        public byte MaxBrightness { get; set; } = 0;
        public Shows CurrentShow { get; set; } = Shows.None;
        public AnimationKind CurrentAnimation { get; set; } = AnimationKind.Rainbow;
        public string CurrentColor { get; set; } = "#ffffff";
    }
}
