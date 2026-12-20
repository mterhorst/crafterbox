using CrafterBox.Interop.Plasma;
using CrafterBox.Interop.Plasma.Animations;
using CrafterBox.Models.Plasma;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CrafterBox.Services
{
    public sealed partial class PlasmaService
    {
        private readonly PlasmaHardware _plasma;
        private readonly ConfigService _config;
        private readonly ILogger<PlasmaService> _logger;

        private CancellationTokenSource? _animationCts;
        private Task? _animationTask;
        private CancellationToken _startToken;
        private RunningShow? _running;

        public PlasmaService(PlasmaHardware plasma, ConfigService config, ILogger<PlasmaService> logger)
        {
            _plasma = plasma;
            _config = config;
            _logger = logger;
        }

        public PlasmaSettings GetSettings()
        {
            var isRunning = _animationTask is { IsCompleted: false };

            var settings = new PlasmaSettings
            (
                SPIError: _plasma.Exception?.Message ?? string.Empty,
                AutoStart: _config.PlasmaConfig.AutoStart,
                SPIDevicePath: _config.PlasmaConfig.SPIDevicePath,
                NumberOfLeds: _config.PlasmaConfig.NumberOfLeds,
                MaxBrightness: _config.PlasmaConfig.MaxBrightness,
                Shows: Enum.GetValues<Shows>(),
                Animations: IAnimation.AnimationTypes.ToDictionary(a => a.Key, a => a.Value.Description.Trim()),
                CurrentShow: _config.PlasmaConfig.CurrentShow,
                CurrentAnimation: _config.PlasmaConfig.CurrentAnimation,
                CurrentColor: _config.PlasmaConfig.CurrentColor,
                Running: isRunning ? _running : null
            );

            return settings;
        }

        public void Start(CancellationToken token)
        {
            if (!_plasma.IsAvailable)
            {
                return;
            }

            Stop();

            var config = _config.PlasmaConfig;

            _logger.LogInformation("Starting plasma device of {NumberOfLeds} LEDs with show {Show} and {MaxBrightness} max brightness.", config.NumberOfLeds, config.CurrentShow, config.MaxBrightness);

            _plasma.Driver.Brightness = config.MaxBrightness;

            if (config.CurrentShow == Shows.Color)
            {
                _running = new(Shows.Color, config.CurrentColor);
            }
            else if (config.CurrentShow == Shows.Animation)
            {
                _running = new(Shows.Animation, config.CurrentAnimation.ToString());
            }

            _startToken = token;
            _animationCts = CancellationTokenSource.CreateLinkedTokenSource(token);
            _animationTask = Task.Factory.StartNew(() => RunCurrentShow(_plasma.Driver, _animationCts.Token), _animationCts.Token,
                TaskCreationOptions.LongRunning | TaskCreationOptions.DenyChildAttach,
                TaskScheduler.Default);
        }

        public void Stop()
        {
            _logger.LogInformation("Stopping plasma LED show.");

            _animationCts?.Cancel();

            _animationCts?.Dispose();
            _animationCts = null;
            _animationTask = null;
            _running = null;

            if (!_plasma.IsAvailable)
            {
                return;
            }

            _plasma.Driver.Clear();
            _plasma.Driver.Update(sleepSeconds: null);
        }

        public async Task UpdateSettings(JsonNode settings, CancellationToken token = default)
        {
            var newSettings = JsonSerializer.Deserialize(settings, Json.Default.PlasmaSettings)!;

            await UpdateSettings(newSettings, token);
        }

        public async Task UpdateSettings(PlasmaSettings newSettings, CancellationToken token = default)
        {
            var wasRunning = _animationTask is { IsCompleted: false };

            await PersistSettings(newSettings, token);

            if (wasRunning)
            {
                Start(_startToken);
            }
        }

        private Task PersistSettings(PlasmaSettings newSettings, CancellationToken token)
        {
            var plasma = _config.PlasmaConfig with
            {
                AutoStart = newSettings.AutoStart,
                SPIDevicePath = newSettings.SPIDevicePath,
                NumberOfLeds = newSettings.NumberOfLeds,
                MaxBrightness = newSettings.MaxBrightness,
                CurrentShow = newSettings.CurrentShow,
                CurrentAnimation = newSettings.CurrentAnimation,
                CurrentColor = LEDColor.TryParseHex(newSettings.CurrentColor, out _)
                    ? newSettings.CurrentColor.ToLowerInvariant()
                    : throw new ArgumentException($"Invalid color '{newSettings.CurrentColor}', expected hex value.")
            };

            return PersistConfig(plasma, token);
        }

        private Task PersistConfig(PlasmaConfig plasma, CancellationToken token)
        {
            var config = new PlasmaConfigRoot { Plasma = plasma };

            return _config.UpdateConfig(config, Json.Default.PlasmaConfigRoot, token);
        }

        private void RunCurrentShow(PlasmaDriver driver, CancellationToken token)
        {
            var config = _config.PlasmaConfig;

            try
            {
                if (config.CurrentShow == Shows.Color)
                {
                    if (!LEDColor.TryParseHex(config.CurrentColor, out var color))
                    {
                        throw new InvalidOperationException($"Invalid color '{config.CurrentColor}'.");
                    }

                    _running = new(Shows.Color, config.CurrentColor);
                    driver.Fill(color.Red, color.Green, color.Blue);
                    driver.Update(sleepSeconds: null);

                    token.WaitHandle.WaitOne();
                }
                else if (config.CurrentShow == Shows.Animation)
                {
                    var animation = IAnimation.AnimationTypes[config.CurrentAnimation];
                    _running = new(Shows.Animation, config.CurrentAnimation.ToString());
                    animation.RunAnimation(driver, token);
                }
                else if (config.CurrentShow == Shows.DailyRandom)
                {
                    var rng = new Random(DateOnly.FromDateTime(DateTime.Today).DayNumber);
                    var animations = IAnimation.AllAnimations;
                    var animation = animations[rng.Next(animations.Length)];
                    _running = new(Shows.Animation, animation.ToString());
                    IAnimation.AnimationTypes[animation].RunAnimation(driver, token);
                }
                else if (config.CurrentShow == Shows.ChristmasAdvent)
                {
                    var today = DateOnly.FromDateTime(DateTime.Today);
                    if (today.Month != 12 || today.Day > 24)
                        return;

                    var rng = new Random(today.Year);
                    var shuffled = IAnimation.AllAnimations.ToArray();
                    rng.Shuffle(shuffled);
                    var adventAnimation = shuffled[(today.Day - 1) % shuffled.Length];

                    _running = new(Shows.Animation, adventAnimation.ToString());
                    IAnimation.AnimationTypes[adventAnimation].RunAnimation(driver, token);
                }
                else
                {
                    throw new NotSupportedException();
                }
            }
            catch (OperationCanceledException)
            {
                // Expected cancellation
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Show failed.");
            }
            finally
            {
                driver.Clear();
                driver.Update(sleepSeconds: null);
            }
        }
    }
}
