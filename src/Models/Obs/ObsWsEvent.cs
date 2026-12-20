using System.Text.Json.Nodes;

namespace CrafterBox.Models.Obs
{
    public sealed record ObsWsEvent(string EventType, int EventIntent, JsonObject EventData);
}