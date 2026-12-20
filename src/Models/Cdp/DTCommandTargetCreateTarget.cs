namespace CrafterBox.Models.Cdp
{
    public sealed record DTCommandTargetCreateTarget(string Url, bool NewWindow, string? BrowserContextId = null);
}
