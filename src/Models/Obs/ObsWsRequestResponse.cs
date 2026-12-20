using System.Text.Json.Nodes;

namespace CrafterBox.Models.Obs
{
    public sealed record ObsWsRequestResponse(string RequestType, string RequestId, ObsWsRequestResponseStatus RequestStatus);
    public sealed record ObsWsRequestResponse<TData>(string RequestId, ObsWsRequestResponseStatus RequestStatus, string RequestType, TData ResponseData);

    public sealed record ObsWsRequestResponseStatus(bool Result, int Code, string? Comment);
}