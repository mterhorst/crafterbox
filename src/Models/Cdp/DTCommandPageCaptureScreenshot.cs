namespace CrafterBox.Models.Cdp
{
    public sealed record DTCommandPageCaptureScreenshot(string? Format = null, int? Quality = null, DTCommandPageCaptureScreenshotClip? Clip = null);
    public sealed record DTCommandPageCaptureScreenshotClip(double X, double Y, double Width, double Height, double Scale = 1.0);
}
