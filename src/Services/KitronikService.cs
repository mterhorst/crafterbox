using CrafterBox.Models.Kitronik;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CrafterBox.Services
{
    public sealed class KitronikService : IAsyncDisposable
    {
        private static readonly TimeSpan s_flushInterval = TimeSpan.FromHours(6);

        private static readonly TimeOnly[] s_slotTimes =
        [
            new(9, 0), new(12, 0), new(15, 0), new(16, 0), new(21, 0)
        ];

        private readonly FileInfo _readingsFile = new(Path.Combine(AppContext.BaseDirectory, "data", "readings.json"));
        private readonly FileInfo _snapshotsFile = new(Path.Combine(AppContext.BaseDirectory, "data", "snapshots.json"));

        private readonly SemaphoreSlim _lock = new(initialCount: 1, maxCount: 1);

        private readonly List<KitronikReading> _readings = [];
        private readonly List<KitronikDailySnapshot> _snapshots = [];

        private volatile bool _isLoaded;
        private bool _disposed;
        private bool _readingsDirty;
        private bool _snapshotsDirty;
        private DateTime _lastFlushUtc = DateTime.UtcNow;

        private readonly ConfigService _config;
        private readonly ILogger<KitronikService> _logger;

        public KitronikService(ConfigService config, ILogger<KitronikService> logger)
        {
            _config = config;
            _logger = logger;
        }

        public async Task<KitronikReading?> GetLiveData()
        {
            await EnsureLoaded();
            await _lock.WaitAsync();
            try
            {
                return _readings.Count > 0 ? _readings[^1] : null;
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<KitronikHistory> GetHistoryData()
        {
            await EnsureLoaded();
            await _lock.WaitAsync();
            try
            {
                return new KitronikHistory([.. _readings], [.. _snapshots]);
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task Ingest(KitronikMeasurement measurement)
        {
            if (!_config.KitronikConfig.EnableIngest)
            {
                return;
            }

            await EnsureLoaded();
            var now = DateTime.Now;
            var sample = new KitronikReading(now, measurement);

            await _lock.WaitAsync();
            try
            {
                _readings.Add(sample);
                if (_readings.Count > _config.KitronikConfig.MaxReadings)
                {
                    _readings.RemoveRange(0, _readings.Count - _config.KitronikConfig.MaxReadings);
                }
                _readingsDirty = true;

                RecordSnapshot(now, measurement);
            }
            finally
            {
                _lock.Release();
            }

            if (IsFlushDue())
            {
                _ = Task.Run(() => FlushData());
            }
        }

        public KitronikSettings GetSettings()
        {
            var settings = new KitronikSettings
            (
                EnableIngest: _config.KitronikConfig.EnableIngest,
                MaxReadings: _config.KitronikConfig.MaxReadings,
                MaxDaysSnapshots: _config.KitronikConfig.MaxDaysSnapshots
            );

            return settings;
        }

        public async Task UpdateSettings(JsonNode settings, CancellationToken token = default)
        {
            var newSettings = JsonSerializer.Deserialize(settings, Json.Default.KitronikSettings)!;

            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(newSettings.MaxReadings, 1, $"{nameof(newSettings.MaxReadings)} must be greater than 1.");
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(newSettings.MaxDaysSnapshots, 1, $"{nameof(newSettings.MaxDaysSnapshots)} must be greater than 1.");

            var config = new KitronikConfigRoot
            {
                Kitronik = new KitronikConfig
                {
                    EnableIngest = newSettings.EnableIngest,
                    MaxReadings = newSettings.MaxReadings,
                    MaxDaysSnapshots = newSettings.MaxDaysSnapshots
                }
            };

            await _config.UpdateConfig(config, Json.Default.KitronikConfigRoot, token);
        }

        public async ValueTask DisposeAsync()
        {
            if (_disposed)
                return;

            await FlushData();

            _disposed = true;
            _lock.Dispose();
        }

        private bool IsFlushDue() => DateTime.UtcNow - _lastFlushUtc >= s_flushInterval;

        private async Task EnsureLoaded()
        {
            if (_isLoaded)
                return;

            await _lock.WaitAsync();
            try
            {
                if (_isLoaded)
                    return;

                await Load();
                _lastFlushUtc = DateTime.UtcNow;
                _isLoaded = true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load Kitronik data");
            }
            finally
            {
                _lock.Release();
            }
        }

        private void RecordSnapshot(DateTime now, KitronikMeasurement measurement)
        {
            var today = DateOnly.FromDateTime(now);
            var timeOfDay = TimeOnly.FromDateTime(now);

            for (int i = s_slotTimes.Length - 1; i >= 0; i--)
            {
                var slot = s_slotTimes[i];
                if (timeOfDay < slot)
                    continue;

                if (timeOfDay.ToTimeSpan() - slot.ToTimeSpan() > TimeSpan.FromMinutes(30))
                    return;

                if (_snapshots.Any(d => d.Date == today && d.Index == i))
                    return;

                _snapshots.Add(new KitronikDailySnapshot(today, i, slot, measurement));

                var oldest = today.AddDays(-(_config.KitronikConfig.MaxDaysSnapshots - 1));
                _snapshots.RemoveAll(d => d.Date < oldest);
                _snapshotsDirty = true;
                return;
            }
        }

        private async Task Load()
        {
            Directory.CreateDirectory(_readingsFile.DirectoryName!);

            if (_readingsFile.Exists)
            {
                await using var stream = new FileStream(_readingsFile.FullName, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous);
                var samples = await JsonSerializer.DeserializeAsync(stream, Json.Default.ListKitronikReading);
                if (samples is not null)
                {
                    _readings.AddRange(samples.TakeLast(_config.KitronikConfig.MaxReadings));
                }
            }

            if (_snapshotsFile.Exists)
            {
                await using var stream = new FileStream(_snapshotsFile.FullName, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous);
                var points = await JsonSerializer.DeserializeAsync(stream, Json.Default.ListKitronikDailySnapshot);
                if (points is not null)
                {
                    _snapshots.AddRange(points);
                }
            }

            _logger.LogInformation("Loaded {Samples} Kitronik samples and {Points} datapoints.", _readings.Count, _snapshots.Count);
        }

        private async Task FlushData()
        {
            await _lock.WaitAsync();
            try
            {
                _lastFlushUtc = DateTime.UtcNow;

                if (_readingsDirty)
                {
                    await using var readingsStream = new MemoryStream();
                    await JsonSerializer.SerializeAsync(readingsStream, _readings, Json.Default.ListKitronikReading);
                    readingsStream.Seek(0, SeekOrigin.Begin);
                    await WriteAtomic(_readingsFile, readingsStream);
                    _readingsDirty = false;
                }

                if (_snapshotsDirty)
                {
                    await using var snapshotsStream = new MemoryStream();
                    await JsonSerializer.SerializeAsync(snapshotsStream, _snapshots, Json.Default.ListKitronikDailySnapshot);
                    snapshotsStream.Seek(0, SeekOrigin.Begin);
                    await WriteAtomic(_snapshotsFile, snapshotsStream);
                    _snapshotsDirty = false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to flush Kitronik data.");
            }
            finally
            {
                _lock.Release();
            }
        }

        private static async Task WriteAtomic(FileInfo file, Stream sourceStream)
        {
            Directory.CreateDirectory(file.DirectoryName!);
            var temp = file.FullName + ".tmp";

            var options = new FileStreamOptions
            {
                Mode = FileMode.Create,
                Access = FileAccess.Write,
                Share = FileShare.None,
                Options = FileOptions.Asynchronous,
                BufferSize = 0,
                PreallocationSize = sourceStream.Length
            };

            await using (var destinationFile = new FileStream(temp, options))
            {
                await sourceStream.CopyToAsync(destinationFile);
            }

            File.Move(temp, file.FullName, overwrite: true);
        }
    }
}