using System.Text.Json.Nodes;

namespace CrafterBox.Models.Cdp
{
    public sealed record IdMessageResponse(int Id, string? SessionId, JsonObject Json, IEnumerable<string> Errors);
}
