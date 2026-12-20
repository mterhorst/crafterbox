using System.Text.Json.Nodes;

namespace CrafterBox.Models.Obs
{
    public sealed record ObsWsRequest(string RequestType, Guid RequestId, JsonObject RequestData);
}