using CrafterBox.Interop.ImageMagick;
using CrafterBox.Models;
using CrafterBox.Models.Cdp;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Threading.Channels;

namespace CrafterBox.Cdp
{
    public sealed class CdpPage : IAsyncDisposable
    {
        public string Url { get; private set; } = "";

        internal bool _isDisposed;

        private readonly CdpConnection _connection;
        private readonly string _targetId;
        private readonly string _sessionId;
        private readonly string _frameId;

        private readonly CancellationTokenSource _pageCts;

        private readonly ConcurrentDictionary<Guid, Channel<DTResponsePageLifecycleEventParams>> _lifecycleChannels = new();

        private readonly Channel<int> _ctxChannel = Channel.CreateBounded<int>(new BoundedChannelOptions(1)
        {
            FullMode = BoundedChannelFullMode.DropOldest
        });

        private int _previousCtxId = 0;
        private int? _activeCtxId;
        private string? _lifecycleEvent = null;

        private CdpPage(CdpConnection connection, string targetId, string sessionId, string frameId, CancellationToken token)
        {
            _connection = connection;
            _targetId = targetId;
            _sessionId = sessionId;
            _frameId = frameId;

            _pageCts = CancellationTokenSource.CreateLinkedTokenSource(token);

            StartListeners();
        }

        public static async Task<CdpPage> CreatePage(CdpConnection connection, string targetId, string sessionId, CancellationToken token)
        {
            var id = RandomNumberGenerator.GetInt32(int.MaxValue);
            var pageEnableCmd = new DTCommand
            (
                Id: id,
                Method: "Page.enable",
                SessionId: sessionId
            );
            var responsePageEnable = await connection.WaitIdMessage(pageEnableCmd, (msg) =>
            {
                return msg.Id == id;
            }, Json.Default.DTResponsePageEnable, token);

            id = RandomNumberGenerator.GetInt32(int.MaxValue);
            var pageGetFrameTreeCmd = new DTCommand
            (
                Id: id,
                Method: "Page.getFrameTree",
                SessionId: sessionId
            );
            var responsePageGetFrameTree = await connection.WaitIdMessage(pageGetFrameTreeCmd, (msg) =>
            {
                return msg.Id == id;
            }, Json.Default.DTResponsePageGetFrameTree, token);

            id = RandomNumberGenerator.GetInt32(int.MaxValue);
            var runtimeEnableCmd = new DTCommand
            (
                Id: id,
                Method: "Runtime.enable",
                SessionId: sessionId
            );
            await connection.WaitIdMessage(runtimeEnableCmd, (msg) =>
            {
                return msg.Id == id;
            }, Json.Default.JsonObject, token);

            id = RandomNumberGenerator.GetInt32(int.MaxValue);
            var pageSetLifecycleEventsEnabledCmd = new DTCommand
            (
                Id: id,
                Method: "Page.setLifecycleEventsEnabled",
                SessionId: sessionId,
                Params: new DTCommandPageSetLifecycleEventsEnabled
                (
                    Enabled: true
                )
            );
            await connection.WaitIdMessage(pageSetLifecycleEventsEnabledCmd, (msg) =>
            {
                return msg.Id == id;
            }, Json.Default.JsonObject, token);

            return new CdpPage(connection,
                            targetId,
                            sessionId,
                            responsePageGetFrameTree.Result.FrameTree.Frame.Id,
                            token);
        }

        public async Task<string> GetContent()
        {
            var id = RandomNumberGenerator.GetInt32(int.MaxValue);
            var runtimeCallFunctionOnCmd = new DTCommand
            (
                Id: id,
                Method: "Runtime.callFunctionOn",
                SessionId: _sessionId,
                Params: new DTCommandRuntimeCallFunctionOn
                (
                    FunctionDeclaration: """
                        () => {
                            let retVal = "";
                            if (document.doctype)
                                retVal = new XMLSerializer().serializeToString(document.doctype);
                            if (document.documentElement)
                                retVal += document.documentElement.outerHTML;
                            return retVal;
                        }
                        """,
                    ExecutionContextId: await WaitExecutionContextCreated(),
                    ReturnByValue: true,
                    AwaitPromise: true,
                    UserGesture: true
                )
            );
            var responseRuntimeCallFunctionOn = await _connection.WaitIdMessage(runtimeCallFunctionOnCmd, (msg) =>
            {
                return msg.Id == id;
            }, Json.Default.DTResponseRuntimeCallFunctionOn, _pageCts.Token);

            return responseRuntimeCallFunctionOn.Result.Result.Value;
        }

        public async Task SetCookie(string name, string value, string url)
        {
            var id = RandomNumberGenerator.GetInt32(int.MaxValue);
            var setCookieCmd = new DTCommand
            (
                Id: id,
                Method: "Network.setCookie",
                SessionId: _sessionId,
                Params: new DTCommandSetCookie
                (
                    Name: name,
                    Value: value,
                    Url: url,
                    Secure: false,
                    HttpOnly: false
                )
            );

            await _connection.WaitIdMessage(setCookieCmd, (msg) =>
            {
                return msg.Id == id;
            }, Json.Default.DTCommandSetCookie, _pageCts.Token);
        }

        public async Task SetContent(string html)
        {
            var id = RandomNumberGenerator.GetInt32(int.MaxValue);
            var runtimeCallFunctionOnCmd = new DTCommand
            (
                Id: id,
                Method: "Runtime.callFunctionOn",
                SessionId: _sessionId,
                Params: new DTCommandRuntimeCallFunctionOn
                (
                    FunctionDeclaration: """
                        html => {
                            document.open();
                            document.write(html);
                            document.close();
                        }
                        """,
                    ExecutionContextId: await WaitExecutionContextCreated(),
                    ReturnByValue: true,
                    AwaitPromise: true,
                    UserGesture: true,
                    Arguments:
                    [
                        new(Value: html)
                    ]
                )
            );
            var responseRuntimeCallFunctionOn = await _connection.WaitIdMessage(runtimeCallFunctionOnCmd, (msg) =>
            {
                return msg.Id == id;
            }, Json.Default.DTResponseRuntimeCallFunctionOn, _pageCts.Token);
        }

        public async Task<DataUri> CaptureScreenshot(string format = "png", int? quality = null, Rectangle? clip = null)
        {
            var id = RandomNumberGenerator.GetInt32(int.MaxValue);
            var captureScreenshotCmd = new DTCommand
            (
                Id: id,
                Method: "Page.captureScreenshot",
                SessionId: _sessionId
            );

            if (clip is not null)
            {
                captureScreenshotCmd = captureScreenshotCmd with
                {
                    Params = new DTCommandPageCaptureScreenshot
                    {
                        Format = format,
                        Quality = quality,
                        Clip = new DTCommandPageCaptureScreenshotClip
                        (
                            X: clip.Value.X,
                            Y: clip.Value.Y,
                            Width: clip.Value.Width,
                            Height: clip.Value.Height
                        )
                    }
                };
            }

            var responseCaptureScreenshot = await _connection.WaitIdMessage(captureScreenshotCmd, (msg) =>
            {
                return msg.Id == id;
            }, Json.Default.DTResponsePageCaptureScreenshot, _pageCts.Token);


            var mimeType = Enum.Parse<MagickFormat>(format, ignoreCase: true);
            return DataUri.FromBase64(responseCaptureScreenshot.Result.Data, mimeType);
        }

        public async Task Navigate([StringSyntax(StringSyntaxAttribute.Uri)] string url)
        {
            var id = RandomNumberGenerator.GetInt32(int.MaxValue);
            var setContentsCmd = new DTCommand
            (
                Id: id,
                Method: "Page.navigate",
                SessionId: _sessionId,
                Params: new DTCommandPageNavigate
                (
                    Url = url
                )
            );
            var responsePageNavigate = await _connection.WaitIdMessage(setContentsCmd, (msg) =>
            {
                return msg.Id == id;
            }, Json.Default.DTResponsePageNavigate, _pageCts.Token);

            await WaitForLoad(responsePageNavigate.Result.LoaderId);
        }

        public async Task SetViewport(int width, int height, double deviceScaleFactor = 1.0)
        {
            var id = RandomNumberGenerator.GetInt32(int.MaxValue);
            var setDeviceMetricsCmd = new DTCommand
            (
                Id: id,
                Method: "Emulation.setDeviceMetricsOverride",
                SessionId: _sessionId,
                Params: new DTCommandEmulationSetDeviceMetricsOverride
                (
                    Width: width,
                    Height: height,
                    DeviceScaleFactor: deviceScaleFactor,
                    Mobile: false
                )
            );
            await _connection.WaitIdMessage(setDeviceMetricsCmd, (msg) =>
            {
                return msg.Id == id;
            }, Json.Default.JsonObject, _pageCts.Token);
        }

        private async IAsyncEnumerable<DTResponsePageLifecycleEventParams> WaitAllLifecycleEvents([EnumeratorCancellation] CancellationToken token)
        {
            var channel = Channel.CreateUnbounded<DTResponsePageLifecycleEventParams>();
            var guid = Guid.NewGuid();
            _lifecycleChannels.TryAdd(guid, channel);

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(token, _pageCts.Token);

            while (!cts.IsCancellationRequested && await channel.Reader.WaitToReadAsync(cts.Token))
            {
                yield return await channel.Reader.ReadAsync(token);
            }

            channel.Writer.Complete();
            _lifecycleChannels.TryRemove(guid, out _);
        }

        private async Task WaitForLoad(string loaderId)
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(_pageCts.Token);

            cts.CancelAfter(TimeSpan.FromSeconds(30));

            await foreach (var evt in WaitAllLifecycleEvents(cts.Token))
            {
                if (string.Equals(evt.LoaderId, loaderId, StringComparison.Ordinal) &&
                    string.Equals(evt.Name, "load", StringComparison.Ordinal))
                {
                    cts.Cancel();
                }
            }
        }

        public async Task Reload(bool ignoreCache = true)
        {
            var id = RandomNumberGenerator.GetInt32(int.MaxValue);
            var pageReloadCmd = new DTCommand
            (
                Id: id,
                Method: "Page.reload",
                SessionId: _sessionId,
                Params: new DTCommandPageReload
                (
                    IgnoreCache: ignoreCache
                )
            );
            _ = await _connection.WaitIdMessage(pageReloadCmd, (msg) =>
            {
                return msg.Id == id;
            }, Json.Default.JsonObject, _pageCts.Token);
        }

        private void StartListeners()
        {
            _ = Task.Run(async () =>
            {
                await foreach (var msg in _connection.WaitMethodMessages(msg =>
                {
                    return msg.Method == "Runtime.executionContextsCleared" && msg.SessionId == _sessionId;
                }, Json.Default.JsonObject, _pageCts.Token))
                {
                    _activeCtxId = null;
                }
            }, _pageCts.Token);

            _ = Task.Run(async () =>
            {
                await foreach (var msg in _connection.WaitMethodMessages(msg =>
                {
                    return msg.Method == "Runtime.executionContextCreated" && msg.SessionId == _sessionId;
                }, Json.Default.DTResponseRuntimeExecutionContextCreated, _pageCts.Token))
                {
                    if (msg.Params.Context.AuxData.FrameId == _frameId)
                    {
                        _previousCtxId = msg.Params.Context.Id;
                        _activeCtxId = msg.Params.Context.Id;

                        await _ctxChannel.Writer.WriteAsync(msg.Params.Context.Id);
                    }
                }
            }, _pageCts.Token);

            _ = Task.Run(async () =>
            {
                await foreach (var msgLifecycle in _connection.WaitMethodMessages(msg =>
                {
                    return msg.Method == "Page.lifecycleEvent" && msg.SessionId == _sessionId;
                }, Json.Default.DTResponsePageLifecycleEvent, _pageCts.Token))
                {
                    _lifecycleEvent = msgLifecycle.Params.Name;

                    foreach (var channel in _lifecycleChannels)
                    {
                        await channel.Value.Writer.WriteAsync(msgLifecycle.Params);
                    }
                }
            }, _pageCts.Token);

            _ = Task.Run(async () =>
            {
                await foreach (var msg in _connection.WaitMethodMessages(msg =>
                {
                    return msg.Method == "Page.navigatedWithinDocument" && msg.SessionId == _sessionId;
                }, Json.Default.DTResponsePageFrameNavigatedWithinDocument, _pageCts.Token))
                {
                    Url = msg.Params.Url;
                }
            }, _pageCts.Token);

            _ = Task.Run(async () =>
            {
                await foreach (var msgNavigated in _connection.WaitMethodMessages(msg =>
                {
                    return msg.Method == "Page.frameNavigated" && msg.SessionId == _sessionId;
                }, Json.Default.DTResponsePageFrameNavigated, _pageCts.Token))
                {
                    Url = msgNavigated.Params.Frame.UrlFragment is null
                        ? msgNavigated.Params.Frame.Url
                        : $"{msgNavigated.Params.Frame.Url}{msgNavigated.Params.Frame.UrlFragment}";
                }
            }, _pageCts.Token);
        }

        private async Task<int> WaitExecutionContextCreated()
        {
            await WaitIdle();

            int? ctxId = null;

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(_pageCts.Token);
            cts.CancelAfter(TimeSpan.FromMilliseconds(250));

            try
            {
                ctxId = await _ctxChannel.Reader.ReadAsync(cts.Token);
                ctxId = await _ctxChannel.Reader.ReadAsync(cts.Token);
            }
            catch { }

            return ctxId ?? _activeCtxId ?? _previousCtxId;
        }

        public async ValueTask DisposeAsync()
        {
            _isDisposed = true;

            var id = RandomNumberGenerator.GetInt32(int.MaxValue);
            var closeTargetCmd = new DTCommand
            (
                Id: id,
                Method: "Target.closeTarget",
                SessionId: _sessionId,
                Params: new DTCommandTargetCloseTarget
                (
            TargetId: _frameId
                )
            );

            try
            {
                var responsePageNavigate = await _connection.WaitIdMessage(closeTargetCmd, (msg) =>
                    {
                        return msg.Id == id;
                    }, Json.Default.JsonObject, _pageCts.Token);
            }
            catch { }

            try { _pageCts.Cancel(); } catch { } finally { _pageCts.Dispose(); }
        }

        public async Task WaitIdle(CancellationToken token = default)
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(_pageCts.Token, token);

            while (!cts.IsCancellationRequested && !IsIdle())
            {
                await Task.Delay(25, cts.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }

        private bool IsIdle()
        {
            var lifecycleEvents = new List<string> { "DOMContentLoaded", "networkIdle", "InteractiveTime" };
            return lifecycleEvents.Any(x => string.Equals(x, _lifecycleEvent, StringComparison.Ordinal));
        }
    }
}
