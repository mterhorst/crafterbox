using CrafterBox.Models.Github;
using CrafterBox.Services;

namespace CrafterBox.Http
{
    public sealed class GithubHttp
    {
        private readonly HttpClient _httpClient;
        private readonly ConfigService _config;

        public GithubHttp(HttpClient httpClient, ConfigService config)
        {
            _httpClient = httpClient;
            _config = config;
        }

        public async Task<GithubRelease> GetLatestRelease(CancellationToken token = default)
        {
            var repository = _config.DeviceConfig.GithubRepository?.Trim('/');

            if (string.IsNullOrWhiteSpace(repository))
                throw new InvalidOperationException("Github repository is not configured.");

            var path = $"repos/{repository}/releases/latest";
            return (await _httpClient.GetFromJsonAsync(path, Json.Default.GithubRelease, token))!;
        }

        public Task<Stream> DownloadAssetAsStream(GithubAsset asset, CancellationToken token = default)
        {
            return _httpClient.GetStreamAsync(asset.BrowserDownloadUrl, token);
        }
    }
}
