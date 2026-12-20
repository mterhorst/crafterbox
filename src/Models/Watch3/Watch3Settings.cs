namespace CrafterBox.Models.Watch3
{
    public record Watch3Settings(ObsSettings ObsConfig,
                               string SavedRecordingsPath,
                               int StorageLimitGB);
    public sealed record ObsSettings(string Directory, string ExeName);
}
