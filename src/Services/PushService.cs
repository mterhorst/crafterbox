using CrafterBox.Http;
using CrafterBox.Models;
using Microsoft.Extensions.Caching.Memory;
using System.Text.Json;

namespace CrafterBox.Services
{
    public sealed class PushService
    {
        /// <summary>Azure App Service only persists /home/ across restarts.</summary>
        private readonly FileInfo _subscriptionFile = new FileInfo(Path.Combine(!Program.IsDevice() ? "/home" : AppContext.BaseDirectory, "data", "push-subscription.json"));

        private readonly IMemoryCache _cache;
        private readonly IHostEnvironment _environment;
        private readonly HostedHttp _http;
        private readonly ILogger<PushService> _logger;

        private readonly SemaphoreSlim _subscriptionLock = new(1, 1);
        private PushSubscription? _clientPushSubscription;
        private bool _subscriptionLoaded;

        private bool PersistToDisk => !_environment.IsDevelopment();

        public PushService(IMemoryCache cache, IHostEnvironment environment, HostedHttp http, ILogger<PushService> logger)
        {
            _cache = cache;
            _environment = environment;
            _http = http;
            _logger = logger;
        }

        public async Task<Stream> PreparePush(PushPayload payload, CancellationToken token)
        {
            var message = new MemoryStream();
            await JsonSerializer.SerializeAsync(message, payload, Json.Default.PushPayload, token);
            message.Seek(0, SeekOrigin.Begin);

            if (message.Length > VapidHttp.MAX_PAYLOAD_SIZE)
            {
                var guid = Guid.CreateVersion7();

                if (Program.IsDevice())
                {
                    await _http.SendPushData(guid, message, token);
                }
                else
                {
                    StoreMessage(guid, message);
                }

                var path = new PathString("/api/push/data");
                var pathWithQuery = path.Add(QueryString.Create("id", guid.ToString()));

                payload = payload with
                {
                    Data = JsonSerializer.SerializeToNode(new BlobResource
                    (
                        DataIsBlob: true,
                        Id: guid,
                        ResourceUri: new Uri(pathWithQuery, UriKind.Relative)
                    ), Json.Default.BlobResource)!
                };

                var message2 = new MemoryStream();
                await JsonSerializer.SerializeAsync(message2, payload, Json.Default.PushPayload, token);
                message2.Seek(0, SeekOrigin.Begin);

                _logger.LogInformation("Push payload exceeded maximum size, created blob with ID {id}.", guid);

                return message2;
            }
            else
            {
                return message;
            }
        }

        public async Task<Stream> RetrievePushData(Guid id, CancellationToken token)
        {
            var isDevice = Program.IsDevice();

            _logger.LogInformation("Retrieving push data with ID {id} on {type}.", id, isDevice ? "device" : "server");

            if (isDevice)
            {
                return await _http.FetchPushData(id, token);
            }

            if (!_cache.TryGetValue<MemoryStream>(id, out var message))
            {
                var exception = new KeyNotFoundException("Push data not found.");
                _logger.LogError(exception, "Push data with ID {id} not found.", id);
            }

            _cache.Remove(id);

            return message!;
        }

        public void StoreMessage(Guid id, Stream message)
        {
            _logger.LogInformation("Storing push data with ID {id} in cache.", id);
            _cache.Set(id, message, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1),
                Priority = CacheItemPriority.High,
                PostEvictionCallbacks =
                    {
                        new PostEvictionCallbackRegistration
                        {
                            EvictionCallback = (key, value, reason, state) =>
                            {
                                if (reason == EvictionReason.Expired && value is Stream stream)
                                {
                                    stream.Dispose();
                                }
                            }
                        }
                    }
            });
        }

        public async Task SetClientSubscription(PushSubscription subscription, CancellationToken token = default)
        {
            await _subscriptionLock.WaitAsync(token);
            try
            {
                if (_subscriptionLoaded && _clientPushSubscription == subscription)
                {
                    _logger.LogInformation("Client push subscription unchanged, skipping write.");
                    return;
                }

                _logger.LogInformation("Setting client push subscription.");

                _clientPushSubscription = subscription;
                _subscriptionLoaded = true;

                if (!PersistToDisk)
                    return;

                try
                {
                    _subscriptionFile.Directory?.Create();

                    await using var stream = new FileStream(_subscriptionFile.FullName, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.Asynchronous);
                    await JsonSerializer.SerializeAsync(stream, subscription, Json.Default.PushSubscription, token);
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Failed to persist client push subscription to disk.");
                }
            }
            finally
            {
                _subscriptionLock.Release();
            }
        }

        public async Task<PushSubscription?> GetClientSubscription(CancellationToken token = default)
        {
            await _subscriptionLock.WaitAsync(token);
            try
            {
                if (!_subscriptionLoaded)
                {
                    _clientPushSubscription = await ReadFromDisk(token);
                    _subscriptionLoaded = true;
                }

                if (_clientPushSubscription is null)
                {
                    _logger.LogInformation("No client subscription found.");
                }

                return _clientPushSubscription;
            }
            finally
            {
                _subscriptionLock.Release();
            }
        }

        public async Task OnClear(CancellationToken token = default)
        {
            await _subscriptionLock.WaitAsync(token);
            try
            {
                if (PersistToDisk)
                {
                    _subscriptionFile.Refresh();

                    if (_subscriptionFile.Exists)
                    {
                        _logger.LogInformation("Clearing client push subscription from disk.");
                        _subscriptionFile.Delete();
                    }
                }

                _clientPushSubscription = null;
                _subscriptionLoaded = true;
            }
            finally
            {
                _subscriptionLock.Release();
            }
        }

        private async Task<PushSubscription?> ReadFromDisk(CancellationToken token)
        {
            if (!PersistToDisk)
                return null;

            try
            {
                await using var stream = new FileStream(_subscriptionFile.FullName, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous);
                var subscription = await JsonSerializer.DeserializeAsync(stream, Json.Default.PushSubscription, token);

                _logger.LogInformation("Loaded client push subscription from disk.");
                return subscription;
            }
            catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
            {
                return null;
            }
            catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
            {
                _logger.LogError(exception, "Failed to read client push subscription from disk, ignoring stored file.");
                return null;
            }
        }
    }
}