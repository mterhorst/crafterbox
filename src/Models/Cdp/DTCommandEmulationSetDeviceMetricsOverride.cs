namespace CrafterBox.Models.Cdp
{
    public sealed record DTCommandEmulationSetDeviceMetricsOverride(int Width, int Height, double DeviceScaleFactor, bool Mobile);
}