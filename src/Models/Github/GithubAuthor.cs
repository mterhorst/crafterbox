using System.Text.Json.Serialization;

namespace CrafterBox.Models.Github
{
    public sealed record GithubAuthor(
        string Login,
        int Id,
        [property: JsonPropertyName("node_id")] string NodeId,
        [property: JsonPropertyName("avatar_url")] Uri AvatarUrl,
        [property: JsonPropertyName("gravatar_id")] string? GravatarId,
        Uri Url,
        [property: JsonPropertyName("html_url")] Uri HtmlUrl,
        [property: JsonPropertyName("followers_url")] Uri FollowersUrl,
        [property: JsonPropertyName("following_url")] string FollowingUrl,
        [property: JsonPropertyName("gists_url")] string GistsUrl,
        [property: JsonPropertyName("starred_url")] string StarredUrl,
        [property: JsonPropertyName("subscriptions_url")] Uri SubscriptionsUrl,
        [property: JsonPropertyName("organizations_url")] Uri OrganizationsUrl,
        [property: JsonPropertyName("repos_url")] Uri ReposUrl,
        [property: JsonPropertyName("events_url")] string EventsUrl,
        [property: JsonPropertyName("received_events_url")] Uri ReceivedEventsUrl,
        string Type,
        [property: JsonPropertyName("site_admin")] bool SiteAdmin);
}
