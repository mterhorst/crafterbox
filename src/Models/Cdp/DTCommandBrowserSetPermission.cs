namespace CrafterBox.Models.Cdp
{
    public sealed record DTCommandBrowserSetPermission(DTPermissionDescriptor Permission, string Setting, string? Origin = null);

    public sealed record DTPermissionDescriptor(string Name);
}
