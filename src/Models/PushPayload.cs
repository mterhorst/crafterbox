using System.Text.Json.Nodes;

namespace CrafterBox.Models
{
    public sealed record PushPayload(Guid Id, PushSubscription Subscription, CommandType Type, JsonNode Data);

    public enum CommandType
    {
        // General
        GetSystemInfo,
        ShutdownDevice,

        // Watch3
        GetOffer,
        GetAnswer,
        StartStream,
        StopStream,

        // Inky
        GetInkySettings,
        UpdateInkySettings,
        PreviewScene,

        // Plasma
        GetPlasmaSettings,
        UpdatePlasmaSettings,
        StartShow,
        StopShow,

        // Kitronik
        GetKitronikLive,
        GetKitronikHistory,
        GetKitronikSettings,
        UpdateKitronikSettings,
    }
}
