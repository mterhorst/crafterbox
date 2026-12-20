using System.Text.Json.Nodes;

namespace CrafterBox.Models.Obs
{
    public sealed record ObsWsRoot(int Op, JsonNode D);
}