namespace CrafterBox.Models.Kitronik
{
    public sealed record KitronikSettings(bool EnableIngest, int MaxReadings, int MaxDaysSnapshots);
}
