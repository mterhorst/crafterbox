using CrafterBox.ImageMagick;
using CrafterBox.Interop.Inky;
using CrafterBox.Models;
using CrafterBox.Models.Cdp;
using CrafterBox.Models.Github;
using CrafterBox.Models.Inky;
using CrafterBox.Models.Kitronik;
using CrafterBox.Models.Obs;
using CrafterBox.Models.Plasma;
using CrafterBox.Models.Watch3;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace CrafterBox
{
    [JsonSourceGenerationOptions(
        UseStringEnumConverter = true,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        Converters = [typeof(DataUriJsonConverter)])]

    [JsonSerializable(typeof(JsonObject))]
    [JsonSerializable(typeof(JsonArray))]
    [JsonSerializable(typeof(List<List<JsonNode>>))]
    [JsonSerializable(typeof(List<Array>))]

    [JsonSerializable(typeof(MagickImage))]

    [JsonSerializable(typeof(ErrorResponse))]
    [JsonSerializable(typeof(PushServiceConfig))]
    [JsonSerializable(typeof(DeviceConfigRoot))]
    [JsonSerializable(typeof(PushSubscription))]
    [JsonSerializable(typeof(RTCSessionDescriptionInit))]
    [JsonSerializable(typeof(SubscriptionInfo))]
    [JsonSerializable(typeof(PushPayload))]
    [JsonSerializable(typeof(BlobResource))]
    [JsonSerializable(typeof(EntraIdTokenResponse))]
    [JsonSerializable(typeof(EEPROM))]
    [JsonSerializable(typeof(Watch3Settings))]
    [JsonSerializable(typeof(Watch3ConfigRoot))]
    [JsonSerializable(typeof(InkySettings))]
    [JsonSerializable(typeof(InkyConfigRoot))]
    [JsonSerializable(typeof(InkyOverlayInfo))]
    [JsonSerializable(typeof(PlasmaSettings))]
    [JsonSerializable(typeof(PlasmaConfigRoot))]
    [JsonSerializable(typeof(KitronikSettings))]
    [JsonSerializable(typeof(KitronikConfigRoot))]
    [JsonSerializable(typeof(SystemInfo))]
    [JsonSerializable(typeof(UpdateCheckResponse))]
    [JsonSerializable(typeof(KitronikMeasurement))]
    [JsonSerializable(typeof(KitronikHistory))]
    [JsonSerializable(typeof(KitronikReading))]
    [JsonSerializable(typeof(List<KitronikReading>))]
    [JsonSerializable(typeof(List<KitronikDailySnapshot>))]

    [JsonSerializable(typeof(DTJsonVersionResponse))]
    [JsonSerializable(typeof(DTCommand))]
    [JsonSerializable(typeof(DTCommandTargetAttachToTarget))]
    [JsonSerializable(typeof(DTCommandPageNavigate))]
    [JsonSerializable(typeof(DTCommandPageReload))]
    [JsonSerializable(typeof(DTCommandPageCaptureScreenshot))]
    [JsonSerializable(typeof(DTCommandTargetCreateTarget))]
    [JsonSerializable(typeof(DTCommandTargetActivateTarget))]
    [JsonSerializable(typeof(DTCommandTargetCloseTarget))]
    [JsonSerializable(typeof(DTCommandSetCookie))]
    [JsonSerializable(typeof(DTCommandBrowserSetPermission))]
    [JsonSerializable(typeof(DTCommandEmulationSetDeviceMetricsOverride))]
    [JsonSerializable(typeof(DTCommandPageSetLifecycleEventsEnabled))]
    [JsonSerializable(typeof(DTResponseTargetAttachToTarget))]
    [JsonSerializable(typeof(DTResponseRuntimeCallFunctionOn))]
    [JsonSerializable(typeof(DTResponsePageNavigate))]
    [JsonSerializable(typeof(DTResponseRuntimeExecutionContextCreated))]
    [JsonSerializable(typeof(DTResponsePageLifecycleEvent))]
    [JsonSerializable(typeof(DTResponsePageFrameNavigatedWithinDocument))]
    [JsonSerializable(typeof(DTResponsePageFrameNavigated))]
    [JsonSerializable(typeof(DTResponsePageEnable))]
    [JsonSerializable(typeof(DTResponsePageGetFrameTree))]
    [JsonSerializable(typeof(DTResponsePageCaptureScreenshot))]
    [JsonSerializable(typeof(DTResponseTargetCreateTarget))]
    [JsonSerializable(typeof(DTResponseGetTargets))]

    [JsonSerializable(typeof(ObsWsRoot))]
    [JsonSerializable(typeof(ObsWsIdentify))]
    [JsonSerializable(typeof(ObsWsRequest))]
    [JsonSerializable(typeof(ObsWsIdentified))]
    [JsonSerializable(typeof(ObsWsRequestResponse))]
    [JsonSerializable(typeof(ObsWsRequestResponse<ObsWsGetRecordStatusResponse>))]
    [JsonSerializable(typeof(ObsWsRequestResponse<ObsWsGetStreamStatusResponse>))]
    [JsonSerializable(typeof(ObsWsRequestResponseStatus))]
    [JsonSerializable(typeof(ObsWsEvent))]
    [JsonSerializable(typeof(ObsWsRecordFileChangedEvent))]

    [JsonSerializable(typeof(GithubRelease))]
    public partial class Json : JsonSerializerContext
    {

    }
}
