using CrafterBox.Cdp;
using CrafterBox.ImageMagick;
using CrafterBox.Interop.Inky;
using CrafterBox.Models;
using CrafterBox.Models.Inky;
using System.Drawing;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace CrafterBox.Services
{
    public sealed partial class InkyService
    {
        public const string DefaultPresetName = "Default";

        [GeneratedRegex(@"\.(png|jpe?g)$", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 5000)]
        private static partial Regex _imageExtensions { get; }

        private readonly InkyHardware _inkyHardware;
        private readonly ConfigService _config;
        private readonly CdpBrowser _browser;
        private readonly ILogger<InkyService> _logger;

        public InkyService(InkyHardware inky, ConfigService config, CdpBrowser browser, ILogger<InkyService> logger)
        {
            _inkyHardware = inky;
            _config = config;
            _browser = browser;
            _logger = logger;
        }

        public async Task<InkySettings> GetSettings(CancellationToken token = default)
        {
            var settings = new InkySettings
            (
                EepromError: _inkyHardware.Exception?.Message ?? string.Empty,
                Eeprom: _inkyHardware.EEPROM,
                ImageLocation: _config.InkyConfig.ImageLocation,
                ActiveImage: _config.InkyConfig.ActiveImage,
                ActivePreset: _config.InkyConfig.ActivePreset,
                Images: await GetImages(token),
                Presets: _config.InkyConfig.Presets.Select(x => new InkyPreset
                (
                    x.Name,
                    x.Images,
                    new InkyScene
                    (
                        x.Scene.Enabled,
                        x.Scene.SceneName,
                        x.Scene.StartTime,
                        x.Scene.Duration
                    ),
                    new InkyRotation
                    (
                        x.ImageRotation.Enabled,
                        x.ImageRotation.StartTime,
                        x.ImageRotation.RotationInterval,
                        x.ImageRotation.IsRotationRandom
                    )
                )),
                AzMaps: new InkyAzMaps
                (
                    ApiKey: _config.InkyConfig.AzMapsConfig.ApiKey,
                    Language: _config.InkyConfig.AzMapsConfig.Language,
                    Latitude: _config.InkyConfig.AzMapsConfig.Latitude,
                    Longitude: _config.InkyConfig.AzMapsConfig.Longitude
                )
            );

            return settings;
        }

        public async Task<InkyPreset> GetActivePreset(InkySettings settings)
        {
            return settings.Presets.First(x => string.Equals(x.Name, settings.ActivePreset));
        }

        public async Task<bool> IsImageInPreset(string imageName, CancellationToken token = default)
        {
            var activePreset = await GetActivePreset(await GetSettings(token));
            return activePreset.Images.Any(x => string.Equals(x, imageName, StringComparison.Ordinal));
        }

        public async Task UpdateSettings(JsonNode settings, CancellationToken token = default)
        {
            var newSettings = JsonSerializer.Deserialize(settings, Json.Default.InkySettings)!;

            if (!newSettings.Presets.Any(x => string.Equals(x.Name, DefaultPresetName, StringComparison.OrdinalIgnoreCase)))
            {
                throw new Exception($"The '{DefaultPresetName}' preset must exist.");
            }

            if (!Directory.Exists(newSettings.ImageLocation))
            {
                throw new Exception($"The image location path is required.");
            }

            var imagesChanged = await SaveImages(newSettings);
            var isImageInPreset = await IsImageInPreset(newSettings.ActiveImage, token);

            var activePreset = await GetActivePreset(newSettings);
            var nextImage = await GetNextImage(activePreset, token);

            var activeImage = newSettings.ActiveImage;

            if ((imagesChanged || !isImageInPreset) && nextImage is not null)
            {
                SetImage(nextImage);
                activeImage = nextImage.Name;
            }

            var config = new InkyConfigRoot
            {
                Inky = new InkyConfig
                {
                    ImageLocation = newSettings.ImageLocation,
                    ActiveImage = activeImage,
                    ActivePreset = newSettings.ActivePreset,
                    Presets = [.. newSettings.Presets.Select(x => new InkyPresetConfig
                    {
                        Name = x.Name,
                        Images = [.. x.Images],
                        Scene = new InkySceneConfig
                        {
                            Enabled = x.Scene.Enabled,
                            SceneName = x.Scene.SceneName,
                            StartTime = x.Scene.StartTime,
                            Duration = x.Scene.Duration
                        },
                        ImageRotation = new InkyRotationConfig
                        {
                            Enabled = x.ImageRotation.Enabled,
                            StartTime = x.ImageRotation.StartTime,
                            RotationInterval = x.ImageRotation.RotationInterval,
                            IsRotationRandom = x.ImageRotation.IsRotationRandom
                        }
                    })],
                    AzMapsConfig = new InkyAzMapsConfig
                    {
                        ApiKey = newSettings.AzMaps.ApiKey,
                        Language = newSettings.AzMaps.Language,
                        Latitude = newSettings.AzMaps.Latitude,
                        Longitude = newSettings.AzMaps.Longitude
                    }
                }
            };

            await _config.UpdateConfig(config, Json.Default.InkyConfigRoot, token);
        }

        public async Task<InkyImage?> GetNextImage(InkyPreset preset, CancellationToken token = default)
        {
            var images = await GetImages(token);

            if (!images.Any())
            {
                return null;
            }

            if (preset.Images.FirstOrDefault() is not { } firstImage)
            {
                return null;
            }

            if (images.FirstOrDefault(x => string.Equals(x.Name, firstImage)) is not { } image)
            {
                return null;
            }

            return image;
        }

        public async Task<MagickImage?> GetSceneImage(string sceneName, CancellationToken token = default)
        {
            var browserSession = await _browser.Launch(true, "InkyProfile", 51340);

            var page = (await browserSession.GetPages()).First();
            var path = new PathString($"/assets/inky-overlays/{sceneName}");

            var width = _inkyHardware.EEPROM?.Width ?? 1600;
            var height = _inkyHardware.EEPROM?.Height ?? 1200;

            await page.SetViewport(width, height);
            await page.Navigate(_config.DeviceConfig.ClientHost + path);

            await page.WaitIdle(token);

            if (token.IsCancellationRequested)
                return null;

            var dataUri = await page.CaptureScreenshot("jpeg", 80, new Rectangle
            {
                X = 0,
                Y = 0,
                Width = width,
                Height = height
            });

            await browserSession.CloseBrowser();

            var imageData = Convert.FromBase64String(dataUri.Data);
            return new MagickImage(imageData);
        }

        private async Task<IEnumerable<InkyImage>> GetImages(CancellationToken token = default)
        {
            try
            {
                var imageDir = new DirectoryInfo(_config.InkyConfig.ImageLocation);
                var images = new List<InkyImage>();

                foreach (var file in imageDir.EnumerateFiles().Where(x => _imageExtensions.IsMatch(x.Name)))
                {
                    var bytes = await File.ReadAllBytesAsync(file.FullName, token);

                    using var image = new MagickImage(bytes);

                    images.Add(new InkyImage
                    (
                        Name: file.Name,
                        Resolution: new Size(width: (int)image.Width, height: (int)image.Height),
                        DataUri: new DataUri
                        (
                            MimeType: image.Format,
                            Data: Convert.ToBase64String(bytes)
                        )
                    ));
                }

                return images;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get images from {Location}", _config.InkyConfig.ImageLocation);
                return [];
            }
        }

        private async Task<bool> SaveImages(InkySettings settings)
        {
            var imageDir = new DirectoryInfo(settings.ImageLocation);
            var existingFiles = imageDir.EnumerateFiles()
                .Where(x => _imageExtensions.IsMatch(x.Name))
                .ToDictionary(x => x.Name, StringComparer.OrdinalIgnoreCase);

            var incomingImages = settings.Images.ToDictionary(x => x.Name, StringComparer.OrdinalIgnoreCase);

            var changed = false;

            foreach (var image in incomingImages.Values)
            {
                if (!existingFiles.ContainsKey(image.Name))
                {
                    using var magick = new MagickImage(image.DataUri);
                    var filePath = Path.Combine(_config.InkyConfig.ImageLocation, image.Name);
                    magick.Save(filePath);
                    changed = true;
                }
            }

            foreach (var file in existingFiles.Values)
            {
                if (!incomingImages.ContainsKey(file.Name))
                {
                    try
                    {
                        file.Delete();
                        changed = true;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to delete image {ImageName}", file.Name);
                    }
                }
            }

            return changed;
        }

        private void SetImage(InkyImage image)
        {
            if (!_inkyHardware.IsAvailable)
            {
                _logger.LogWarning("Inky hardware is not available. Cannot set image.");
                return;
            }

            using var magick = new MagickImage(image.DataUri);

            if (_inkyHardware.EEPROM.Width != image.Resolution.Width || _inkyHardware.EEPROM.Height != image.Resolution.Height)
            {
                magick.Resize(_inkyHardware.EEPROM.Width, _inkyHardware.EEPROM.Height);
            }

            _logger.LogInformation("Setting Inky image to {ImageName}", image.Name);
            _inkyHardware.Driver.SetImage(magick);
        }
    }
}
