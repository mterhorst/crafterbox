using CrafterBox.Models.Obs;
using System.Buffers;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Net.WebSockets;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;

namespace CrafterBox.Services
{
    public sealed class ObsService
    {
        [MemberNotNullWhen(true, nameof(_session))]
        public bool IsConnected => !(_session is not { } session || session.IsDisposed);

        [MemberNotNullWhen(false, nameof(Exception))]
        public bool IsAvailable => Exception is null;
        public Exception? Exception { get; private set; }
        private readonly SemaphoreSlim _obsLock = new(initialCount: 1, maxCount: 1);

        private readonly IServiceProvider _services;
        private readonly IHostApplicationLifetime _lifetime;
        private readonly ConfigService _config;
        private readonly ILogger<ObsService> _logger;

        private ObsWebsocketSession? _session;

        public ObsService(IServiceProvider services, IHostApplicationLifetime lifetime, ConfigService config, ILogger<ObsService> logger)
        {
            _services = services;
            _lifetime = lifetime;
            _config = config;
            _logger = logger;
        }

        public bool IsObsRunning
        {
            get
            {
                var processes = Process.GetProcessesByName(_config.Watch3Config.ObsConfig.ExeName);
                int i = 0;
                for (; i < processes.Length; i++)
                {
                    using var proc = processes[i];
                }
                return i > 0;
            }
        }

        public async ValueTask<ObsWebsocketSession?> GetSession()
        {
            await _obsLock.WaitAsync();

            try
            {
                if (!IsConnected)
                {
                    var session = ActivatorUtilities.CreateInstance<ObsWebsocketSession>(_services);
                    try
                    {
                        await session.Connect(_lifetime.ApplicationStopping);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to connect to OBS websocket.");
                        Exception = ex;
                        await session.DisposeAsync();
                        return null;
                    }
                    _session = session;
                }

                Exception = null;
            }
            finally
            {
                _obsLock.Release();
            }

            return _session;
        }

        public async Task<bool> LaunchApp(CancellationToken token = default)
        {
            if (IsObsRunning)
                return false;

            var isWindows = OperatingSystem.IsWindows();
            var exeName = isWindows ? $"{_config.Watch3Config.ObsConfig.ExeName}.exe" : _config.Watch3Config.ObsConfig.ExeName;

            await _obsLock.WaitAsync(token);

            try
            {
                var startInfo = new ProcessStartInfo
                {
                    WorkingDirectory = _config.Watch3Config.ObsConfig.Directory,
                    FileName = Path.Combine(_config.Watch3Config.ObsConfig.Directory, exeName)
                };
                var process = Process.Start(startInfo)!;

                if (isWindows)
                {
                    process.WaitForInputIdle(Timeout.Infinite);
                }
            }
            finally
            {
                _obsLock.Release();
            }

            return true;
        }
    }

    public sealed class ObsWebsocketSession : IAsyncDisposable
    {
        public readonly Uri ObsUri = new UriBuilder("ws", "localhost", 8081).Uri;

        public bool IsDisposed;

        private ClientWebSocket? _client;

        private readonly CancellationTokenSource _cts = new CancellationTokenSource();

        private readonly ILogger<ObsWebsocketSession> _logger;

        private readonly ConcurrentDictionary<string, TaskCompletionSource<ObsWsRoot>> _pendingRequests = new();

        public ObsWebsocketSession(ILogger<ObsWebsocketSession> logger)
        {
            _logger = logger;
        }

        public async Task Connect(CancellationToken token)
        {
            ObsWsException.ThrowIfInit(_client);
            _client = new ClientWebSocket();

            token.Register(async () =>
            {
                await DisposeAsync();
            });

            await _client.ConnectAsync(ObsUri, CancellationToken.None);

            _ = Task.Run(async () =>
            {
                try
                {
                    while (!token.IsCancellationRequested)
                    {
                        var buffer = new Memory<byte>(new byte[2048]);
                        var writer = new ArrayBufferWriter<byte>();

                        ValueWebSocketReceiveResult result;
                        do
                        {
                            result = await _client.ReceiveAsync(buffer, _cts.Token);
                            writer.Write(buffer[..result.Count].Span);
                        } while (!result.EndOfMessage);

                        var reader = new Utf8JsonReader(writer.WrittenSpan);

                        var op = 0;

                        while (reader.Read())
                        {
                            if (reader.TokenType == JsonTokenType.PropertyName)
                            {
                                var prop = reader.GetString();

                                if (string.Equals(prop, "d", StringComparison.Ordinal))
                                {
                                    reader.Skip();
                                }

                                if (string.Equals(prop, "op", StringComparison.Ordinal))
                                {
                                    reader.Read();
                                    op = reader.GetInt32();
                                    break;
                                }
                            }
                        }

                        var response = JsonSerializer.Deserialize(writer.WrittenMemory.Span, Json.Default.ObsWsRoot)!;

                        if (response.Op == 2)
                        {
                            if (_pendingRequests.TryGetValue(string.Empty, out var tcs))
                            {
                                tcs.TrySetResult(response);
                            }
                        }
                        else if (response.D["requestId"]?.GetValue<string>() is { } requestId)
                        {
                            if (_pendingRequests.TryGetValue(requestId, out var tcs))
                            {
                                tcs.TrySetResult(response);
                            }
                        }
                        else if (response.D["eventType"]?.GetValue<string>() is { } eventType)
                        {
                            if (_pendingRequests.TryGetValue(eventType, out var tcs))
                            {
                                tcs.TrySetResult(response);
                            }
                        }
                    }
                }
                catch
                {
                }
            }, token);

            await SendIdentifyRequest(token);
        }

        public async Task<T> SendRequest<T>(string name, JsonTypeInfo<T> typeInfo, CancellationToken token)
        {
            return await SendRequest(name, typeInfo, null, token);
        }

        public async Task<T> SendRequest<T>(string name, JsonTypeInfo<T> typeInfo, JsonObject? RequestData, CancellationToken token = default)
        {
            var id = Guid.NewGuid();
            var request = new ObsWsRoot
            (
                Op: 6,
                D: JsonSerializer.SerializeToNode(new ObsWsRequest(name, id, RequestData ?? []), Json.Default.ObsWsRequest)!
            );
            return await WaitSendRequest(request, id.ToString(), typeInfo, token);
        }

        public async Task<ObsWsRequestResponse> StartStream(CancellationToken token = default) =>
            await SendRequest("StartStream", Json.Default.ObsWsRequestResponse, token);

        public async Task<ObsWsRequestResponse> StopStream(CancellationToken token = default) =>
            await SendRequest("StopStream", Json.Default.ObsWsRequestResponse, token);

        public async Task<ObsWsGetStreamStatusResponse> GetStreamStatus(CancellationToken token = default) =>
            (await SendRequest("GetStreamStatus", Json.Default.ObsWsRequestResponseObsWsGetStreamStatusResponse, token)).ResponseData;

        public async Task<ObsWsRequestResponse> StartRecord(CancellationToken token = default) =>
            await SendRequest("StartRecord", Json.Default.ObsWsRequestResponse, token);

        public async Task<ObsWsRequestResponse> StopRecord(CancellationToken token = default) =>
            await SendRequest("StopRecord", Json.Default.ObsWsRequestResponse, token);

        public async Task<ObsWsGetRecordStatusResponse> GetRecordStatus(CancellationToken token = default) =>
            (await SendRequest("GetRecordStatus", Json.Default.ObsWsRequestResponseObsWsGetRecordStatusResponse, token)).ResponseData;

        public async Task<ObsWsRequestResponse> SplitRecordFile(CancellationToken token = default) =>
            await SendRequest("SplitRecordFile", Json.Default.ObsWsRequestResponse, token);

        public async Task<ObsWsRecordFileChangedEvent> RecordFileChanged(CancellationToken token = default) =>
            await WaitEvent("RecordFileChanged", Json.Default.ObsWsRecordFileChangedEvent, token);

        public async ValueTask DisposeAsync()
        {
            IsDisposed = true;
            _pendingRequests.Clear();
            try { await StopStream(); } catch { }
            await Disconnect();
            _client?.Dispose();
            _cts.Dispose();
        }

        private async Task<T> WaitEvent<T>(string eventName, JsonTypeInfo<T> typeInfo, CancellationToken token = default)
        {
            var tcs = new TaskCompletionSource<ObsWsRoot>(TaskCreationOptions.RunContinuationsAsynchronously);
            _pendingRequests.TryAdd(eventName, tcs);

            var result = await tcs.Task.WaitAsync(token);

            _pendingRequests.TryRemove(eventName, out _);

            return result.D.Deserialize(Json.Default.ObsWsEvent)!.EventData.Deserialize(typeInfo)!;
        }

        private async Task<T> WaitSendRequest<T>(ObsWsRoot request,
                                                 string id,
                                                 JsonTypeInfo<T> typeInfo,
                                                 CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(_client);
            ObjectDisposedException.ThrowIf(IsDisposed, _client);

            var tcs = new TaskCompletionSource<ObsWsRoot>(TaskCreationOptions.RunContinuationsAsynchronously);
            _pendingRequests.TryAdd(id, tcs);

            await _client.SendAsync(JsonSerializer.SerializeToUtf8Bytes(request, Json.Default.ObsWsRoot),
                                    WebSocketMessageType.Text,
                                    endOfMessage: true,
                                    token);

            var result = await tcs.Task.WaitAsync(token);

            _logger.LogInformation("Received OBS websocket message {id} {msg}", id, result);

            _pendingRequests.TryRemove(id, out _);

            return result.D.Deserialize(typeInfo)!;
        }

        private async Task Disconnect()
        {
            ArgumentNullException.ThrowIfNull(_client);
            if (_client.State == WebSocketState.Closed)
                return;

            await _client.CloseAsync(WebSocketCloseStatus.NormalClosure, statusDescription: null, CancellationToken.None);
        }

        private async Task<ObsWsIdentified> SendIdentifyRequest(CancellationToken token = default)
        {
            var request = new ObsWsRoot
            (
                Op: 1,
                D: JsonSerializer.SerializeToNode(new ObsWsIdentify(1, null, 64), Json.Default.ObsWsIdentify)!
            );
            return await WaitSendRequest(request, string.Empty, Json.Default.ObsWsIdentified, token);
        }

        private sealed record ObsWsMessage(int Op, ObsWsRoot Message);

        private sealed class ObsWsException() : Exception
        {
            public static void ThrowIfInit(ClientWebSocket? client)
            {
                if (client is not null)
                    throw new ObsWsException();
            }
        }
    }
}
