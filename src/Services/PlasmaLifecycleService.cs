using CrafterBox.Interop.Plasma;
using CrafterBox.Models.Plasma;

namespace CrafterBox.Services
{
    public sealed class PlasmaLifecycleService : BackgroundService
    {
        private readonly PlasmaService _plasma;
        private readonly PlasmaHardware _hardware;
        private readonly ConfigService _config;
        private readonly ILogger<PlasmaLifecycleService> _logger;

        private IDisposable? _monitorDisposable;
        private CancellationTokenSource? _rotationCts;

        public PlasmaLifecycleService(PlasmaService plasma, PlasmaHardware hardware, ConfigService config, ILogger<PlasmaLifecycleService> logger)
        {
            _plasma = plasma;
            _hardware = hardware;
            _config = config;
            _logger = logger;
        }

        //[DebuggerStepThrough]
        protected override async Task ExecuteAsync(CancellationToken bgToken)
        {
            using var debouncer = new Debouncer(TimeSpan.FromSeconds(3));
            _monitorDisposable = _config.PlasmaConfigMonitor.OnChange((_, _) => debouncer.Debouce(() =>
            {
                _logger.LogInformation("Plasma config changed, rescheduling rotation.");
                _rotationCts?.Cancel();
            }));

            while (!bgToken.IsCancellationRequested)
            {
                var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(bgToken);
                _rotationCts = linkedCts;

                try
                {
                    await RunAsync(linkedCts.Token);
                }
                catch (OperationCanceledException)
                {
                    // Run again
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in Plasma lifecycle service.");
                    break;
                }
                finally
                {
                    linkedCts.Cancel();
                    linkedCts.Dispose();
                }
            }
        }

        private async Task RunAsync(CancellationToken token)
        {
            if (!_hardware.IsAvailable)
            {
                throw new Exception("Hardware unavailable for Plasma.");
            }

            var settings = _plasma.GetSettings();

            if (settings.AutoStart)
            {
                _logger.LogInformation("Plasma auto-start is enabled, starting Plasma.");
                _plasma.Start(token);
            }

            // DailyRandom and ChristmasAdvent restart at midnight 
            var delay = settings.CurrentShow is Shows.DailyRandom or Shows.ChristmasAdvent
                ? DateTime.Today.AddDays(1) - DateTime.Now
                : Timeout.InfiniteTimeSpan;

            await Task.Delay(delay, token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        public override void Dispose()
        {
            _monitorDisposable?.Dispose();
            _rotationCts?.Dispose();

            if (_hardware.IsAvailable)
            {
                _plasma.Stop();
            }
        }
    }
}
