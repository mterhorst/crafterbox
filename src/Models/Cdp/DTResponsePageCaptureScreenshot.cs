namespace CrafterBox.Models.Cdp
{
    public sealed record DTResponsePageCaptureScreenshot(int Id, string SessionId, DTResponsePageCaptureScreenshotResult Result);
    public sealed record DTResponsePageCaptureScreenshotResult(string Data);
}
