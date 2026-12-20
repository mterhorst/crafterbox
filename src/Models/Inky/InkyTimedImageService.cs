using CrafterBox.Interop.Inky;
using CrafterBox.Services;

namespace CrafterBox.Models.Inky
{
    public sealed class InkyTimedImageService : BackgroundService
    {
        private readonly InkyService _inky;
        private readonly InkyHardware _hardware;
        private readonly ConfigService _config;
        private readonly ILogger<InkyTimedImageService> _logger;

        private IDisposable? _monitorDisposable;
        private CancellationTokenSource? _rotationCts;

        public InkyTimedImageService(InkyService inky, InkyHardware hardware, ConfigService config, ILogger<InkyTimedImageService> logger)
        {
            _inky = inky;
            _hardware = hardware;
            _config = config;
            _logger = logger;
        }

        //[DebuggerStepThrough]
        protected override async Task ExecuteAsync(CancellationToken bgToken)
        {
            var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(bgToken);
            _rotationCts = linkedCts;

            using var debouncer = new Debouncer(TimeSpan.FromSeconds(3));
            _monitorDisposable = _config.InkyConfigMonitor.OnChange((_, _) => debouncer.Debouce(() =>
            {
                _logger.LogInformation("Inky config changed, rescheduling rotation.");
                _rotationCts?.Cancel();
            }));

            while (!bgToken.IsCancellationRequested)
            {
                try
                {
                    await RunAsync(linkedCts.Token);
                }
                catch (OperationCanceledException) when (!bgToken.IsCancellationRequested)
                {
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in Inky timed image service.");
                    await Task.Delay(Timeout.Infinite, linkedCts.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                }
                finally
                {
                    linkedCts.Cancel();
                    linkedCts.Dispose();
                    linkedCts = CancellationTokenSource.CreateLinkedTokenSource(bgToken);
                    _rotationCts = linkedCts;
                }
            }
        }

        private async Task RunAsync(CancellationToken token)
        {
            if (!_hardware.IsAvailable)
            {
                throw new InkyTimedImageException("Hardware unavailable for image rotation or scene.", InkyTimedImageException.InkyTimedImageError.HardwareUnavailable);
            }

            var settings = await _inky.GetSettings(token);
            var preset = await _inky.GetActivePreset(settings);

            if (!preset.ImageRotation.Enabled && !preset.Scene.Enabled)
            {
                throw new InkyTimedImageException("No configuration found for image rotation or scene.", InkyTimedImageException.InkyTimedImageError.NoConfig);
            }

            if (preset.ImageRotation.Enabled && !preset.Images.Any())
            {
                throw new InkyTimedImageException("No images found in preset for rotation.", InkyTimedImageException.InkyTimedImageError.NoImagesInPreset);
            }

            var rotation = preset.ImageRotation;
            var scene = preset.Scene;
            int currentIndex = 0;

            while (!token.IsCancellationRequested)
            {
                var now = DateTime.Now;

                // Handle active scene window
                if (scene.Enabled && IsInSceneWindow(now, scene, out var sceneEnd))
                {
                    _logger.LogInformation("Scene overlay starting.");
                    try
                    {
                        using var image = await _inky.GetSceneImage(scene.SceneName, token) ??
                            throw new InkyTimedImageException($"Failed to generate scene image for scene '{scene.SceneName}'.", InkyTimedImageException.InkyTimedImageError.SceneGenerationError);

                        image.Resize(_hardware.EEPROM.Width, _hardware.EEPROM.Height);
                        _hardware.Driver.SetImage(image);

                        await Task.Delay(sceneEnd - now, token);
                    }
                    finally
                    {
                        _logger.LogInformation("Scene overlay ended.");
                    }
                    continue;
                }

                // Scene-only: wait until next scene window
                if (!rotation.Enabled)
                {
                    var delay = TimeUntilNext(now, scene.StartTime);
                    _logger.LogInformation("Waiting {Delay} until scene start time {StartTime}.", delay, scene.StartTime);
                    await Task.Delay(delay, token);
                    continue;
                }

                // Wait for rotation start time if not yet reached today, wake early for scene
                if (rotation.StartTime > TimeOnly.FromDateTime(now))
                {
                    var delay = now.Date.Add(rotation.StartTime.ToTimeSpan()) - now;
                    if (scene.Enabled)
                        delay = Min(delay, TimeUntilNext(now, scene.StartTime));

                    _logger.LogInformation("Waiting {Delay} until rotation start time {StartTime}.", delay, rotation.StartTime);
                    await Task.Delay(delay, token);
                    continue;
                }

                // Show next rotation image
                currentIndex = rotation.IsRotationRandom
                    ? Random.Shared.Next(preset.Images.Count())
                    : (currentIndex + 1) % preset.Images.Count();

                var nextImageName = preset.Images.ElementAt(currentIndex);
                var nextImage = settings.Images.FirstOrDefault(img => string.Equals(img.Name, nextImageName));
                if (nextImage is not null)
                {
                    _hardware.Driver.SetImage(Convert.FromBase64String(nextImage.DataUri.Data));
                }

                // Wait for rotation interval, wake early for approaching scene
                var waitTime = rotation.RotationInterval;
                if (scene.Enabled)
                    waitTime = Min(waitTime, TimeUntilNext(DateTime.Now, scene.StartTime));

                await Task.Delay(waitTime, token);
            }
        }

        private static bool IsInSceneWindow(DateTime now, InkyScene scene, out DateTime sceneEnd)
        {
            var todayStart = now.Date.Add(scene.StartTime.ToTimeSpan());
            sceneEnd = todayStart.Add(scene.Duration);
            return now >= todayStart && now < sceneEnd;
        }

        private static TimeSpan TimeUntilNext(DateTime now, TimeOnly startTime)
        {
            var todayStart = now.Date.Add(startTime.ToTimeSpan());
            return now < todayStart ? todayStart - now : todayStart.AddDays(1) - now;
        }

        private static TimeSpan Min(TimeSpan a, TimeSpan b) => a < b ? a : b;

        public override void Dispose()
        {
            _monitorDisposable?.Dispose();
            _rotationCts?.Dispose();

            base.Dispose();
        }
    }

    public sealed class InkyTimedImageException(string message, InkyTimedImageException.InkyTimedImageError error) : Exception(message)
    {
        public readonly InkyTimedImageError Error = error;

        public enum InkyTimedImageError
        {
            NoConfig,
            HardwareUnavailable,
            NoImagesInPreset,
            SceneGenerationError
        }
    }
}
