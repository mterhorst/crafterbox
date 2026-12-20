using System.Text.Json.Serialization;

namespace CrafterBox.Models.Github
{
    public sealed record GithubReactions(
        Uri Url,
        [property: JsonPropertyName("total_count")] int TotalCount,
        [property: JsonPropertyName("+1")] int PlusOne,
        [property: JsonPropertyName("-1")] int MinusOne,
        int Laugh,
        int Hooray,
        int Confused,
        int Heart,
        int Rocket,
        int Eyes);
}
