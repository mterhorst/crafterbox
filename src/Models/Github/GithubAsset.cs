using System.Text.Json.Serialization;

namespace CrafterBox.Models.Github
{
    public sealed record GithubAsset(
        Uri Url,
        int Id,
        [property: JsonPropertyName("node_id")] string NodeId,
        string Name,
        string? Label,
        GithubAuthor? Uploader,
        [property: JsonPropertyName("content_type")] string ContentType,
        string State,
        int Size,
        [property: JsonPropertyName("download_count")] int DownloadCount,
        [property: JsonPropertyName("created_at")] DateTime CreatedAt,
        [property: JsonPropertyName("updated_at")] DateTime UpdatedAt,
        [property: JsonPropertyName("digest")] string? Digest,
        [property: JsonPropertyName("browser_download_url")] Uri BrowserDownloadUrl);
}
