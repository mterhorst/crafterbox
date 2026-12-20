using CrafterBox.Models;
using CrafterBox.Services;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Mime;
using System.Text;

namespace CrafterBox.Http
{
    public sealed class HostedHttp
    {
        private readonly HttpClient _client;
        private readonly ConfigService _config;

        public HostedHttp(HttpClient client, ConfigService config)
        {
            _client = client;
            _config = config;
        }

        public async Task RegisterHostedNotifications(PushSubscription subscription, CancellationToken token = default)
        {
            var url = new UriBuilder(_config.DeviceConfig.HostedHost)
            {
                Path = "api/register_subscription"
            }.Uri;

            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Content = JsonContent.Create(subscription, Json.Default.PushSubscription);
            request.Headers.Add("Cookie", $"{nameof(PushName)}={Enum.GetName(PushName.PushClient)!}");
            await _client.SendAsync(request, token);
        }

        public async Task SendPushData(Guid id, Stream payload, CancellationToken token)
        {
            var url = new UriBuilder(_config.DeviceConfig.HostedHost)
            {
                Path = "api/push/data",
                Query = QueryString.Create("id", id.ToString()).Value
            }.Uri;

            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Content = new StreamContent(payload);
            await _client.SendAsync(request, token);
        }

        public async Task<Stream> FetchPushData(Guid id, CancellationToken token)
        {
            var url = new UriBuilder(_config.DeviceConfig.HostedHost)
            {
                Path = "api/push/data",
                Query = QueryString.Create("id", id.ToString()).Value
            }.Uri;

            return await _client.GetStreamAsync(url, token);
        }
    }

    public sealed class HostedHttpHandler : DelegatingHandler
    {
        private static EntraIdTokenResponse? s_entraIdTokenResponse;
        private static DateTime? s_issuedAt;

        private readonly ConfigService _config;
        private readonly IHttpClientFactory _clientFactory;
        private readonly ILogger<HostedHttpHandler> _logger;

        public HostedHttpHandler(ConfigService config, IHttpClientFactory clientFactory, ILogger<HostedHttpHandler> logger)
        {
            _config = config;
            _clientFactory = clientFactory;
            _logger = logger;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            if (s_entraIdTokenResponse is null ||
                s_issuedAt is null ||
                DateTime.UtcNow > s_issuedAt.Value.AddSeconds(s_entraIdTokenResponse.ExpiresIn))
            {
                var entraIdConfig = _config.DeviceConfig.EntraId;

                try
                {
                    using var client = _clientFactory.CreateClient();

                    using var tokenResponse = await client.SendAsync(new HttpRequestMessage
                    {
                        Method = HttpMethod.Post,
                        RequestUri = new UriBuilder("https://login.microsoftonline.com")
                        {
                            Path = $"{entraIdConfig.TenantId}/oauth2/v2.0/token"
                        }.Uri,
                        Content = new FormUrlEncodedContent(
                        [
                            new KeyValuePair<string, string>("client_id", entraIdConfig.ClientId),
                            new KeyValuePair<string, string>("client_secret", entraIdConfig.ClientSecret),
                            new KeyValuePair<string, string>("scope", entraIdConfig.Scope),
                            new KeyValuePair<string, string>("grant_type", "client_credentials")
                        ])
                    }, token);

                    if (!tokenResponse.IsSuccessStatusCode)
                    {
                        throw new HttpRequestException(await tokenResponse.Content.ReadAsStringAsync(token), null, tokenResponse.StatusCode);
                    }

                    s_entraIdTokenResponse = (await tokenResponse.Content.ReadFromJsonAsync(Json.Default.EntraIdTokenResponse, token))!;
                    s_issuedAt = DateTime.UtcNow;
                }
                catch (HttpRequestException hre) when (hre.StatusCode == HttpStatusCode.Unauthorized)
                {
                    _logger.LogError(hre, "Authentication request failed.");
                    return new HttpResponseMessage
                    {
                        StatusCode = hre.StatusCode.Value,
                        Content = new StringContent(hre.Message, Encoding.UTF8, MediaTypeNames.Application.Json)
                    };
                }
                catch
                {
                    throw;
                }
            }

            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", s_entraIdTokenResponse.AccessToken);

            var response = await base.SendAsync(request, token);

            response.EnsureSuccessStatusCode();

            return response;
        }
    }
}