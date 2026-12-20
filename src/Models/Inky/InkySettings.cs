using CrafterBox.Interop.Inky;
using System.Drawing;

namespace CrafterBox.Models.Inky
{
    public sealed record InkySettings(
        string EepromError,
        EEPROM? Eeprom,
        string ImageLocation,
        string ActiveImage,
        string ActivePreset,
        IEnumerable<InkyImage> Images,
        IEnumerable<InkyPreset> Presets,
        InkyAzMaps AzMaps);

    public sealed record InkyImage(string Name, Size Resolution, DataUri DataUri);

    public sealed record InkyPreset(string Name, IEnumerable<string> Images, InkyScene Scene, InkyRotation ImageRotation);

    public sealed record InkyScene(bool Enabled, string SceneName, TimeOnly StartTime, TimeSpan Duration);

    public sealed record InkyRotation(bool Enabled, TimeOnly StartTime, TimeSpan RotationInterval, bool IsRotationRandom);

    public sealed record InkyAzMaps(string ApiKey, string Language, double Latitude, double Longitude);
}
