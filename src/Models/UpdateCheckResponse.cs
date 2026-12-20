namespace CrafterBox.Models
{
    public sealed record UpdateCheckResponse(bool IsAvailable, string CurrentVersion, string? NewVersion);
}
