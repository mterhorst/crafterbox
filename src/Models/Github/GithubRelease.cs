using System.Text.Json.Serialization;

namespace CrafterBox.Models.Github
{
    public sealed record GithubRelease(
        Uri Url,
        [property: JsonPropertyName("assets_url")] Uri AssetsUrl,
        [property: JsonPropertyName("upload_url")] string UploadUrl,
        [property: JsonPropertyName("html_url")] Uri HtmlUrl,
        int Id,
        GithubAuthor Author,
        [property: JsonPropertyName("node_id")] string NodeId,
        [property: JsonPropertyName("tag_name")] string TagName,
        [property: JsonPropertyName("target_commitish")] string TargetCommitish,
        string? Name,
        bool Draft,
        bool Prerelease,
        bool Immutable,
        [property: JsonPropertyName("created_at")] DateTime CreatedAt,
        [property: JsonPropertyName("published_at")] DateTime? PublishedAt,
        IEnumerable<GithubAsset> Assets,
        [property: JsonPropertyName("tarball_url")] Uri? TarballUrl,
        [property: JsonPropertyName("zipball_url")] Uri? ZipballUrl,
        string? Body,
        [property: JsonPropertyName("discussion_url")] Uri? DiscussionUrl,
        GithubReactions? Reactions,
        [property: JsonPropertyName("mentions_count")] int? MentionsCount);
}
