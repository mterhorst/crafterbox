using CrafterBox.Http;
using CrafterBox.Models;
using CrafterBox.Models.Kitronik;
using CrafterBox.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using System.Net.Http.Headers;
using System.Net.Mime;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Channels;

namespace CrafterBox
{
    public static class Routes
    {
        private static readonly Channel<string> _offerChannel =
            Channel.CreateUnbounded<string>(new UnboundedChannelOptions
            {
                SingleReader = false,
                SingleWriter = false
            });

        private static readonly Channel<string> _answerChannel =
            Channel.CreateUnbounded<string>(new UnboundedChannelOptions
            {
                SingleReader = false,
                SingleWriter = false
            });

        public static void RegisterWhipRoutes(RouteGroupBuilder whipApi)
        {
            whipApi.MapPost("/offer", async ([FromServices] ObsService obs, CancellationToken token) =>
            {
                var session = await obs.GetSession() ?? throw obs.Exception!;
                var streamStatus = await session.GetStreamStatus(token);

                if (streamStatus.OutputActive)
                {
                    return Results.BadRequest(new ErrorResponse(Code: 2, Error: "Failed to load stream. Stream already started."));
                }

                await session.StartStream(token);

                if (await _offerChannel.Reader.WaitToReadAsync(token))
                {
                    var sdpOffer = await _offerChannel.Reader.ReadAsync(token);
                    return Results.Content(sdpOffer, "application/sdp");
                }

                return Results.Ok();
            });

            whipApi.MapPost("/answer", async (HttpRequest request, CancellationToken token) =>
            {
                using var streamReader = new HttpRequestStreamReader(request.Body, Encoding.UTF8);
                var sdpAnswer = await streamReader.ReadToEndAsync();

                await _answerChannel.Writer.WriteAsync(sdpAnswer, token);

                return Results.Ok();
            });

            whipApi.MapPost("/", async ([FromServices] ConfigService config,
                                        [FromServices] ILogger<Program> logger,
                                        HttpContext context,
                                        CancellationToken token) =>
            {
                using var streamReader = new HttpRequestStreamReader(context.Request.Body, Encoding.UTF8);
                var sdpOffer = await streamReader.ReadToEndAsync();

                await _offerChannel.Writer.WriteAsync(sdpOffer, token);

                var reader = _answerChannel.Reader;
                string answerSdp;
                try
                {
                    if (await reader.WaitToReadAsync(token))
                    {
                        answerSdp = await reader.ReadAsync(token);
                    }
                    else
                    {
                        return Results.BadRequest(new ErrorResponse(Error: "No answer available."));
                    }
                }
                catch (OperationCanceledException)
                {
                    logger.LogInformation("Canceled while waiting for SDP answer.");
                    return Results.BadRequest();
                }

                var location = new UriBuilder(config.DeviceConfig.ClientHost)
                {
                    Path = $"whip",
                }.Uri;

                context.Response.Headers.Location = location.ToString();
                return Results.Content(
                    content: answerSdp,
                    contentType: MediaTypeHeaderValue.Parse("application/sdp").ToString(),
                    statusCode: StatusCodes.Status201Created);
            });

            whipApi.MapDelete("/", (HttpContext context) =>
            {
                return Results.Ok();
            });
        }

        public static void RegisterApiRoutes(RouteGroupBuilder webApi)
        {
            webApi.MapGet("/vapid_config", ([FromServices] IServiceProvider services, [FromServices] ILogger<Program> logger, HttpRequest request) =>
            {
                if (request.Cookies.TryGetValue(nameof(PushName), out var name) && Enum.TryParse<PushName>(name, out var pushName))
                {
                    logger.LogInformation("Found PushName {pushName}", pushName);
                }
                else
                {
                    logger.LogInformation("Defaulting PushName to {PushName}", PushName.PushUser);
                    pushName = PushName.PushUser;
                }

                logger.LogInformation("Gettting vapid config {pushName}", pushName);

                var pushConfig = services.GetKeyedService<PushServiceConfig>(Enum.GetName(pushName));
                if (pushConfig is null)
                {
                    return Results.BadRequest();
                }

                return Results.Json(pushConfig with { PrivateKey = "" }, Json.Default.PushServiceConfig);
            });

            webApi.MapPost("register_subscription", async ([FromBody] PushSubscription subscription,
                                                           [FromServices] HostedHttp http,
                                                           [FromServices] PushService push,
                                                           [FromServices] ILogger<Program> logger,
                                                           HttpContext context,
                                                           CancellationToken token) =>
            {


                if (subscription is null)
                {
                    return Results.BadRequest();
                }

                if (context.Request.Cookies.TryGetValue(nameof(PushName), out var name) && Enum.TryParse<PushName>(name, out var pushName))
                {
                    logger.LogInformation("Found PushName {pushName}", pushName);
                }
                else
                {
                    logger.LogInformation("Defaulting PushName to {PushName}", PushName.PushUser);
                    pushName = PushName.PushUser;
                }

                logger.LogInformation("Attempting to register {pushName} notifications for subscription: {Subscription}", pushName, subscription);

                if (pushName == PushName.PushClient)
                {
                    if (!Program.IsDevice())
                    {
                        await push.SetClientSubscription(subscription, token);
                    }
                    else
                    {
                        try
                        {
                            logger.LogInformation("Registering hosted notifications for subscription: {Subscription}", subscription);

                            await http.RegisterHostedNotifications(subscription, token);
                            await push.SetClientSubscription(subscription, token);

                            logger.LogInformation("Successfully registered hosted notifications for subscription: {Subscription}", subscription);
                        }
                        catch (Exception ex)
                        {
                            logger.LogError(ex, "Failed to register hosted notifications for subscription: {Subscription}", subscription);
                            return Results.BadRequest();
                        }
                    }
                }

                context.Response.Cookies.Append("SubscriptionId", subscription.Info.Id.ToString());
                return Results.Json(subscription.Info, Json.Default.SubscriptionInfo);
            });

            webApi.MapPost("push", async ([FromBody] PushPayload payload,
                                          [FromServices] VapidHttp vapid,
                                          [FromKeyedServices("PushClient")] PushServiceConfig pushClient,
                                          [FromServices] PushService push,
                                          [FromServices] ILogger<Program> logger,
                                          CancellationToken token) =>
            {
                if (await push.GetClientSubscription(token) is not { } subscription)
                {
                    return Results.BadRequest(new ErrorResponse(Error: "No client subscription found."));
                }

                using var message = await push.PreparePush(payload, token);

                await vapid.RequestPushMessageDelivery(pushClient, subscription, message, token);

                return Results.Ok();
            });

            webApi.MapPost("push/accept", async ([FromBody] PushPayload payload,
                                                 [FromKeyedServices("PushUser")] PushServiceConfig pushUser,
                                                 [FromServices] VapidHttp vapid,
                                                 [FromServices] ObsService obs,
                                                 [FromServices] InkyService inky,
                                                 [FromServices] PlasmaService plasma,
                                                 [FromServices] KitronikService kitronik,
                                                 [FromServices] PushService push,
                                                 [FromServices] EnvCheckService envCheck,
                                                 [FromServices] IHostApplicationLifetime lifetime,
                                                 [FromServices] ILogger<Program> logger,
                                                 HttpContext context) =>
            {
                var token = lifetime.ApplicationStopping;

                if (payload.Data["dataIsBlob"]?.GetValue<bool>() is true && payload.Data["id"]?.GetValue<Guid>() is { } id)
                {
                    payload = payload with
                    {
                        Data = JsonSerializer.Deserialize(await push.RetrievePushData(id, token), Json.Default.JsonNode)?["data"]!
                    };
                }

                var updatedPayload = payload with
                {
                    Data = new JsonObject()
                };

                if (payload.Type == CommandType.StartStream)
                {
                    var peerConnection = await obs.GetSession() ?? throw obs.Exception!;
                    await peerConnection.StartStream(token);
                }
                if (payload.Type == CommandType.StopStream)
                {
                    var peerConnection = await obs.GetSession() ?? throw obs.Exception!;
                    await peerConnection.StopStream(token);
                }
                if (payload.Type == CommandType.GetOffer)
                {
                    var session = await obs.GetSession();
                    if (session is null)
                    {
                        updatedPayload = payload with
                        {
                            Data = JsonSerializer.SerializeToNode(new ErrorResponse(Code: 1, Error: "OBS WebSocket is not available."), Json.Default.ErrorResponse)!
                        };
                    }
                    else
                    {
                        var streamStatus = await session.GetStreamStatus(token);

                        if (streamStatus.OutputActive)
                        {
                            updatedPayload = payload with
                            {
                                Data = JsonSerializer.SerializeToNode(new ErrorResponse
                                (
                                    Code: 2,
                                    Error: "Failed to load stream. Stream already started."
                                ), Json.Default.ErrorResponse)!
                            };
                        }

                        await session.StartStream(token);

                        if (await _offerChannel.Reader.WaitToReadAsync(token))
                        {
                            var sdpOffer = await _offerChannel.Reader.ReadAsync(token);
                            updatedPayload = payload with
                            {
                                Data = JsonSerializer.SerializeToNode(new RTCSessionDescriptionInit
                                (
                                    Sdp: sdpOffer,
                                    Type: RTCSdpType.Offer
                                ), Json.Default.RTCSessionDescriptionInit)!
                            };
                        }
                    }
                }
                if (payload.Type == CommandType.GetAnswer)
                {
                    if (payload.Data["sdp"]?.GetValue<string>() is { } sdpAnswer)
                    {
                        await _answerChannel.Writer.WriteAsync(sdpAnswer, token);
                    }
                }
                if (payload.Type == CommandType.GetSystemInfo)
                {
                    try
                    {
                        updatedPayload = payload with
                        {
                            Data = JsonSerializer.SerializeToNode(envCheck.GetSystemInfo(context.Connection, SystemRole.Device), Json.Default.SystemInfo)!
                        };
                    }
                    catch (Exception ex)
                    {
                        updatedPayload = payload with
                        {
                            Data = JsonSerializer.SerializeToNode(new ErrorResponse(Error: ex.Message), Json.Default.ErrorResponse)!
                        };
                    }
                }
                if (payload.Type == CommandType.ShutdownDevice)
                {
                    // Exit code to signal service manager to power off the device instead
                    const int shutdownExitCode = 42;

                    logger.LogWarning("Device shutdown requested, exiting with code {ExitCode}.", shutdownExitCode);

                    Environment.ExitCode = shutdownExitCode;

                    // Delay so the push response can be delivered before the app stops
                    _ = Task.Run(async () =>
                    {
                        await Task.Delay(TimeSpan.FromSeconds(3));
                        lifetime.StopApplication();
                    });
                }
                if (payload.Type == CommandType.GetInkySettings)
                {
                    try
                    {
                        updatedPayload = payload with
                        {
                            Data = JsonSerializer.SerializeToNode(await inky.GetSettings(token), Json.Default.InkySettings)!
                        };
                    }
                    catch (Exception ex)
                    {
                        updatedPayload = payload with
                        {
                            Data = JsonSerializer.SerializeToNode(new ErrorResponse(Error: ex.Message), Json.Default.ErrorResponse)!
                        };
                    }

                }
                if (payload.Type == CommandType.UpdateInkySettings)
                {
                    JsonNode data = new JsonObject();
                    try
                    {
                        await inky.UpdateSettings(payload.Data, token);
                    }
                    catch (Exception ex)
                    {
                        data = JsonSerializer.SerializeToNode(new ErrorResponse(Error: ex.Message), Json.Default.ErrorResponse)!;
                    }

                    updatedPayload = payload with
                    {
                        Data = data
                    };
                }
                if (payload.Type == CommandType.PreviewScene)
                {
                    try
                    {
                        using var overlay = await inky.GetSceneImage(payload.Data["sceneName"]?.GetValue<string>() ?? string.Empty, token);
                        updatedPayload = payload with
                        {
                            Data = JsonSerializer.SerializeToNode(overlay, Json.Default.MagickImage)!
                        };
                    }
                    catch (Exception ex)
                    {
                        updatedPayload = payload with
                        {
                            Data = JsonSerializer.SerializeToNode(new ErrorResponse(Error: ex.Message), Json.Default.ErrorResponse)!
                        };
                    }
                }
                if (payload.Type == CommandType.GetPlasmaSettings)
                {
                    try
                    {
                        updatedPayload = payload with
                        {
                            Data = JsonSerializer.SerializeToNode(plasma.GetSettings(), Json.Default.PlasmaSettings)!
                        };
                    }
                    catch (Exception ex)
                    {
                        updatedPayload = payload with
                        {
                            Data = JsonSerializer.SerializeToNode(new ErrorResponse(Error: ex.Message), Json.Default.ErrorResponse)!
                        };
                    }
                }
                if (payload.Type == CommandType.UpdatePlasmaSettings)
                {
                    JsonNode data = new JsonObject();
                    try
                    {
                        await plasma.UpdateSettings(payload.Data, token);
                    }
                    catch (Exception ex)
                    {
                        data = JsonSerializer.SerializeToNode(new ErrorResponse(Error: ex.Message), Json.Default.ErrorResponse)!;
                    }

                    updatedPayload = payload with
                    {
                        Data = data
                    };
                }
                if (payload.Type == CommandType.StartShow)
                {
                    try
                    {
                        plasma.Start(token);
                    }
                    catch (Exception ex)
                    {
                        updatedPayload = payload with
                        {
                            Data = JsonSerializer.SerializeToNode(new ErrorResponse(Error: ex.Message), Json.Default.ErrorResponse)!
                        };
                    }
                }
                if (payload.Type == CommandType.StopShow)
                {
                    try
                    {
                        plasma.Stop();
                    }
                    catch (Exception ex)
                    {
                        updatedPayload = payload with
                        {
                            Data = JsonSerializer.SerializeToNode(new ErrorResponse(Error: ex.Message), Json.Default.ErrorResponse)!
                        };
                    }
                }
                if (payload.Type == CommandType.GetKitronikSettings)
                {
                    try
                    {
                        updatedPayload = payload with
                        {
                            Data = JsonSerializer.SerializeToNode(kitronik.GetSettings(), Json.Default.KitronikSettings)!
                        };
                    }
                    catch (Exception ex)
                    {
                        updatedPayload = payload with
                        {
                            Data = JsonSerializer.SerializeToNode(new ErrorResponse(Error: ex.Message), Json.Default.ErrorResponse)!
                        };
                    }
                }
                if (payload.Type == CommandType.UpdateKitronikSettings)
                {
                    JsonNode data = new JsonObject();
                    try
                    {
                        await kitronik.UpdateSettings(payload.Data, token);
                    }
                    catch (Exception ex)
                    {
                        data = JsonSerializer.SerializeToNode(new ErrorResponse(Error: ex.Message), Json.Default.ErrorResponse)!;
                    }

                    updatedPayload = payload with
                    {
                        Data = data
                    };
                }
                if (payload.Type == CommandType.GetKitronikLive)
                {
                    try
                    {
                        var live = await kitronik.GetLiveData();
                        updatedPayload = payload with
                        {
                            Data = live is null
                                ? JsonSerializer.SerializeToNode(new ErrorResponse(Error: "No Kitronik data recorded yet."), Json.Default.ErrorResponse)!
                                : JsonSerializer.SerializeToNode(live, Json.Default.KitronikReading)!
                        };
                    }
                    catch (Exception ex)
                    {
                        updatedPayload = payload with
                        {
                            Data = JsonSerializer.SerializeToNode(new ErrorResponse(Error: ex.Message), Json.Default.ErrorResponse)!
                        };
                    }
                }
                if (payload.Type == CommandType.GetKitronikHistory)
                {
                    try
                    {
                        updatedPayload = payload with
                        {
                            Data = JsonSerializer.SerializeToNode(await kitronik.GetHistoryData(), Json.Default.KitronikHistory)!
                        };
                    }
                    catch (Exception ex)
                    {
                        updatedPayload = payload with
                        {
                            Data = JsonSerializer.SerializeToNode(new ErrorResponse(Error: ex.Message), Json.Default.ErrorResponse)!
                        };
                    }
                }

                using var message = await push.PreparePush(updatedPayload, token);
                await vapid.RequestPushMessageDelivery(pushUser, payload.Subscription, message, token);
                return Results.Ok();
            }).DisableRequestTimeout();

            webApi.MapPost("push/data", async (HttpRequest request,
                                               [FromQuery] Guid id,
                                               [FromServices] PushService push,
                                               CancellationToken token) =>
            {
                var message = new MemoryStream();
                await request.Body.CopyToAsync(message, token);
                message.Seek(0, SeekOrigin.Begin);

                push.StoreMessage(id, message);
                return Results.Accepted();
            });

            webApi.MapGet("push/data", async ([FromQuery] Guid id, [FromServices] PushService push, CancellationToken token) =>
            {
                var message = await push.RetrievePushData(id, token);
                return Results.Stream(message, MediaTypeNames.Application.Json);
            });

            webApi.MapPost("clear_cache", async ([FromServices] PushService push, [FromServices] ILogger<Program> logger, CancellationToken token) =>
            {
                logger.LogInformation("Clearing client push subscription cache.");
                await push.OnClear(token);
                return Results.Ok();
            });

            webApi.MapGet("system_info", ([FromServices] EnvCheckService envCheck, HttpContext context) =>
            {
                return Results.Json(envCheck.GetSystemInfo(context.Connection), Json.Default.SystemInfo);
            });
        }

        public static void RegisterDeviceApiRoutes(RouteGroupBuilder webApi)
        {
            webApi.MapPost("force_subscribe", async ([FromServices] PushService push,
                                                     [FromServices] HostedHttp http,
                                                     [FromServices] ILogger<Program> logger,
                                                     CancellationToken token) =>
            {
                if (!Program.IsDevice())
                {
                    return Results.BadRequest(new ErrorResponse(Error: "Force subscribe is only available on device instances."));
                }

                if (await push.GetClientSubscription(token) is not { } subscription)
                {
                    return Results.BadRequest(new ErrorResponse(Error: "No known client push subscription to re-register."));
                }

                try
                {
                    logger.LogInformation("Force re-registering client push subscription with hosted server: {Subscription}", subscription);
                    await http.RegisterHostedNotifications(subscription, token);
                    logger.LogInformation("Successfully force re-registered client push subscription with hosted server.");
                    return Results.Ok();
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to force re-register client push subscription: {Subscription}", subscription);
                    return Results.BadRequest(new ErrorResponse(Error: ex.Message));
                }
            });

            webApi.MapGet("check_update", async ([FromServices] UpdateService update, CancellationToken token) =>
            {
                try
                {
                    var (isAvailable, release, newVersion) = await update.CheckForUpdatesAsync(token);
                    if (release is null)
                    {
                        return Results.BadRequest(new ErrorResponse(Error: "Unable to retrieve the latest release."));
                    }

                    var response = new UpdateCheckResponse(IsAvailable: isAvailable,
                                                           CurrentVersion: UpdateService.ApplicationVersion.ToString(),
                                                           NewVersion: newVersion?.ToString());
                    return Results.Json(response, Json.Default.UpdateCheckResponse);
                }
                catch (Exception ex)
                {
                    return Results.BadRequest(new ErrorResponse(Error: ex.Message));
                }
            });

            webApi.MapGet("inky_overlay_info", async ([FromServices] ConfigService config, CancellationToken token) =>
            {
                var info = new InkyOverlayInfo
                (
                    UseDummyData: true,
                    BackgroundImage: "default_images/cloud1.webp",
                    AzMaps: config.InkyConfig.AzMapsConfig
                );
                return Results.Json(info, Json.Default.InkyOverlayInfo);
            });

            webApi.MapPost("ingest/BME688", async ([FromBody] KitronikMeasurement data, [FromServices] KitronikService picoSensing) =>
            {
                await picoSensing.Ingest(data);
                return Results.Ok();
            });
        }
    }

    public enum PushName
    {
        PushClient,
        PushUser
    }
}
