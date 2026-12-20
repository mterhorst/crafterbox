using CrafterBox.Interop.Windows;
using CrafterBox.Models.Cdp;
using CrafterBox.Services;
using System.ComponentModel;
using System.Diagnostics;
using System.Net.WebSockets;
using System.Runtime.InteropServices;

namespace CrafterBox.Cdp
{
    public sealed class CdpBrowser : IAsyncDisposable
    {
        public event EventHandler<Exception>? OnConnectionClosed;

        private static event EventHandler<Exception>? _onConnectionClosed;

        private readonly ConfigService _config;
        private readonly IServiceProvider _services;
        private readonly IHostApplicationLifetime _lifetime;
        private readonly HttpClient _http;
        private readonly ILogger<CdpBrowser> _logger;
        private int _browserProcessCount;

        public CdpBrowser(ConfigService config,
                          IServiceProvider services,
                          IHostApplicationLifetime lifetime,
                          HttpClient http,
                          ILogger<CdpBrowser> logger)
        {
            _config = config;
            _services = services;
            _lifetime = lifetime;
            _http = http;
            _logger = logger;

            _http.Timeout = TimeSpan.FromSeconds(5);
        }

        public async Task<CdpBrowserSession> Launch(bool headless, string profile, int port)
        {
            var session = await FetchVersion(port);
            if (session is null)
            {
                StartBrowser(port, headless, profile);
                session = await WaitForSession(port);
            }
            else
            {
                _logger.LogInformation("Reusing existing browser session on port {Port}. WebSocketDebuggerUrl: {WebSocketDebuggerUrl}", port, session.WebSocketDebuggerUrl);
                Interlocked.Increment(ref _browserProcessCount);

                _lifetime.ApplicationStopping.Register(() =>
                {
                    var processes = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(_config.DeviceConfig.BrowserExecutable));

                    foreach (var process in processes)
                    {
                        using (process)
                        {
                            if (IsRemoteDebuggingEnabled(process, port))
                            {
                                process.Kill();
                                break;
                            }
                        }
                    }
                });
            }

            var connection = await Connect(new Uri(session.WebSocketDebuggerUrl));
            var browserSession = ActivatorUtilities.CreateInstance<CdpBrowserSession>(_services, connection, _lifetime.ApplicationStopping);
            return browserSession;
        }

        public async ValueTask DisposeAsync()
        {
            _onConnectionClosed -= RaiseOnConnectionClosed;
            await Task.Delay(TimeSpan.FromSeconds(1));
        }

        private async Task<CdpConnection> Connect(Uri url)
        {
            var client = new ClientWebSocket();
            client.Options.KeepAliveInterval = TimeSpan.Zero;
            await client.ConnectAsync(url, _lifetime.ApplicationStopping);

            var connection = ActivatorUtilities.CreateInstance<CdpConnection>(_services, client);

            _ = connection.StartReciever().ContinueWith((task) =>
            {
                connection.Dispose();
                _onConnectionClosed?.Invoke(null, task.Exception!.GetBaseException());
            }, TaskContinuationOptions.OnlyOnFaulted);

            return connection;
        }

        private void StartBrowser(int port, bool headless, string profile)
        {
            var args = GetArguments(port, headless, profile).ToList();

            var startInfo = new ProcessStartInfo
            {
                FileName = _config.DeviceConfig.BrowserExecutable,
                Arguments = string.Join(' ', args),
                UseShellExecute = true
            };

            var process = new Process
            {
                StartInfo = startInfo
            };

            process.Start();

            var count = Interlocked.Increment(ref _browserProcessCount);

            _lifetime.ApplicationStopping.Register(() =>
            {
                if (!process.HasExited)
                {
                    process.Kill();
                }
            });

            _ = Task.Run(async () =>
            {
                await process.WaitForExitAsync();

                var count = Interlocked.Decrement(ref _browserProcessCount);

                if (count == 0)
                {
                    _lifetime.StopApplication();
                }
            });
        }

        private async Task<DTJsonVersionResponse> WaitForSession(int port)
        {
            const int tryCount = 10;

            for (int i = 0; i < tryCount; i++)
            {
                if (_lifetime.ApplicationStopping.IsCancellationRequested)
                    break;

                var session = await FetchVersion(port);
                if (session is { } currentSession)
                {
                    return currentSession;
                }

                _logger.LogWarning("Failed to fetch browser session (attempt {Attempt} of {MaxAttempts}) on port {Port}. Retrying...", i + 1, tryCount, port);

                await Task.Delay(TimeSpan.FromSeconds(5));
            }

            throw new TimeoutException();
        }

        private async Task<DTJsonVersionResponse?> FetchVersion(int port)
        {
            try
            {
                return await _http.GetFromJsonAsync($"http://127.0.0.1:{port}/json/version", Json.Default.DTJsonVersionResponse);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error trying to launch content on port {Port}.", port);
                return null;
            }
        }

        private IEnumerable<string> GetArguments(int port, bool headless, string profile)
        {
            var profileDir = new DirectoryInfo(Path.Combine(AppContext.BaseDirectory, "data", profile));

            yield return "about:blank";
            yield return $"--remote-debugging-port={port}";
            yield return "--no-first-run";
            yield return "--enable-automation";
            yield return "--disable-prompt-on-repost";
            yield return "--disable-extensions";
            yield return "--disable-component-update";
            yield return "--disable-sync";
            yield return "--disable-features=Translate,BackForwardCache,AcceptCHFrame,MediaRouter,OptimizationHints";
            yield return "--disable-default-apps";
            yield return "--allow-silent-push";
            yield return "--disable-infobars";
            yield return "--disable-client-side-phishing-detection";
            yield return "--disable-gpu";
            yield return "--disable-breakpad";
            yield return "--password-store=basic";
            yield return $"--profile-directory={profile}";
            yield return "--no-profiles";
            yield return $"""--user-data-dir="{profileDir.FullName}" """;

            if (headless)
                yield return "--headless";

            if (OperatingSystem.IsLinux())
            {
                yield return "--no-sandbox";
                yield return "--disable-dev-shm-usage";
            }
        }

        private void RaiseOnConnectionClosed(object? sender, Exception e) => OnConnectionClosed?.Invoke(sender, e);

        private bool IsRemoteDebuggingEnabled(Process process, int port)
        {
            if (!OperatingSystem.IsWindows())
            {
                return false;
            }

            using var processHandle = Win32Interop.OpenProcess(
                Win32Interop.ProcessAccessFlags.QueryInformation | Win32Interop.ProcessAccessFlags.VmRead,
                false,
                process.Id);

            if (processHandle.IsInvalid)
            {
                _logger.LogWarning("Failed to open process {ProcessId}. Error: {Win32Error}", process.Id, Marshal.GetLastWin32Error());
                return false;
            }

            try
            {
                return Win32Interop.GetProcessCommandLine(processHandle).Contains($"--remote-debugging-port={port}", StringComparison.Ordinal);

            }
            catch (Win32Exception ex)
            {
                _logger.LogError(ex, "Failed to read process memory for process {ProcessId}. Error: {NativeErrorCode}", process.Id, ex.NativeErrorCode);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while inspecting process {ProcessId}", process.Id);
                return false;
            }
        }
    }
}
