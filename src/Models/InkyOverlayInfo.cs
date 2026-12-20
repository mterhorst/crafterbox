using CrafterBox.Models.Inky;

namespace CrafterBox.Models
{
    public sealed record InkyOverlayInfo(bool UseDummyData, string? BackgroundImage, InkyAzMapsConfig AzMaps);
}