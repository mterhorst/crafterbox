using CrafterBox.Models;
using CrafterBox.Models.Inky;
using CrafterBox.Models.Kitronik;
using CrafterBox.Models.Plasma;
using CrafterBox.Models.Watch3;
using Microsoft.Extensions.Options;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace CrafterBox.Services
{
    public sealed class ConfigService
    {
        public readonly IOptionsMonitor<DeviceConfig> DeviceConfigMonitor;
        public readonly IOptionsMonitor<Watch3Config> Watch3ConfigMonitor;
        public readonly IOptionsMonitor<InkyConfig> InkyConfigMonitor;
        public readonly IOptionsMonitor<PlasmaConfig> PlasmaConfigMonitor;
        public readonly IOptionsMonitor<KitronikConfig> KitronikConfigMonitor;

        private readonly IConfiguration _configuration;

        public ConfigService(IConfiguration configuration,
                             IOptionsMonitor<DeviceConfig> deviceConfigMonitor,
                             IOptionsMonitor<Watch3Config> watch3ConfigMonitor,
                             IOptionsMonitor<InkyConfig> inkyConfigMonitor,
                             IOptionsMonitor<PlasmaConfig> plasmaConfigMonitor,
                             IOptionsMonitor<KitronikConfig> kitronikConfigMonitor)
        {
            _configuration = configuration;

            DeviceConfigMonitor = deviceConfigMonitor;
            Watch3ConfigMonitor = watch3ConfigMonitor;
            InkyConfigMonitor = inkyConfigMonitor;
            PlasmaConfigMonitor = plasmaConfigMonitor;
            KitronikConfigMonitor = kitronikConfigMonitor;
        }

        public DeviceConfig DeviceConfig => DeviceConfigMonitor.CurrentValue;
        public Watch3Config Watch3Config => Watch3ConfigMonitor.CurrentValue;
        public InkyConfig InkyConfig => InkyConfigMonitor.CurrentValue;
        public PlasmaConfig PlasmaConfig => PlasmaConfigMonitor.CurrentValue;
        public KitronikConfig KitronikConfig => KitronikConfigMonitor.CurrentValue;

        public async Task UpdateConfig<T>(T newConfig, JsonTypeInfo<T> typeInfo, CancellationToken token)
        {
            var settingsFile = GetSettingsFile(newConfig);

            await using (var stream = new FileStream(settingsFile.FullName, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.Asynchronous))
            {
                await JsonSerializer.SerializeAsync(stream, newConfig, typeInfo, token);
            }

            if (_configuration is IConfigurationRoot configRoot)
            {
                configRoot.Reload();
            }
        }

        private FileInfo GetSettingsFile<T>(T config)
        {
            var filename = config switch
            {
                DeviceConfigRoot _ => "appsettings.Device.json",
                Watch3ConfigRoot _ => "appsettings.Watch3.json",
                InkyConfigRoot _ => "appsettings.Inky.json",
                PlasmaConfigRoot _ => "appsettings.Plasma.json",
                KitronikConfigRoot _ => "appsettings.Kitronik.json",
                _ => throw new NotSupportedException($"Type {config?.GetType().Name} is not supported.")
            };
            return new FileInfo(Path.Combine(AppContext.BaseDirectory, filename));
        }
    }

    public sealed class Debouncer : IDisposable
    {
        private readonly CancellationTokenSource _cts = new();
        private readonly TimeSpan _waitTime;
        private int _counter;

        public Debouncer(TimeSpan? waitTime = null)
        {
            _waitTime = waitTime ?? TimeSpan.FromSeconds(3);
        }

        public void Debouce(Action action)
        {
            var current = Interlocked.Increment(ref _counter);

            Task.Delay(_waitTime).ContinueWith(task =>
            {
                if (current == _counter && !_cts.IsCancellationRequested)
                    action();

                task.Dispose();
            }, _cts.Token);
        }

        public void Dispose()
        {
            _cts.Cancel();
        }
    }
}