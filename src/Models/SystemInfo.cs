namespace CrafterBox.Models
{
    public static class SystemRole
    {
        public const string Server = "Server";
        public const string Device = "Device";
    }

    public sealed record SystemInfo(string Role,
                                    string OperatingSystem,
                                    string Architecture,
                                    string DotNetVersion,
                                    string AvailableMemory,
                                    bool IsAot,
                                    string? Url = null,
                                    string? BuildDate = null,
                                    string? BuildEnvironment = null);
}
