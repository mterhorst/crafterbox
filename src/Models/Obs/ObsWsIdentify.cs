namespace CrafterBox.Models.Obs
{
    public sealed record ObsWsIdentify(int RpcVersion, string? Authentication, int EventSubscriptions);
}