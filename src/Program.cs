using CrafterBox.Cdp;
using CrafterBox.FFmpeg;
using CrafterBox.Http;
using CrafterBox.Interop.Inky;
using CrafterBox.Interop.Plasma;
using CrafterBox.Models;
using CrafterBox.Models.Inky;
using CrafterBox.Models.Kitronik;
using CrafterBox.Models.Plasma;
using CrafterBox.Models.Watch3;
using CrafterBox.Services;
using System.Net.Http.Headers;

namespace CrafterBox
{
    public class Program
    {
        public static bool IsDevice() => OperatingSystem.IsLinux() && Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") is null;

        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateSlimBuilder(args);

            builder.Configuration.SetBasePath(AppContext.BaseDirectory);

            builder.Configuration.AddJsonFile("appsettings.json", optional: false, reloadOnChange: false);
            builder.Configuration.AddJsonFile("appsettings.Device.json", optional: true, reloadOnChange: false);
            builder.Configuration.AddJsonFile("appsettings.Inky.json", optional: true, reloadOnChange: false);
            builder.Configuration.AddJsonFile("appsettings.Kitronik.json", optional: true, reloadOnChange: false);
            builder.Configuration.AddJsonFile("appsettings.Plasma.json", optional: true, reloadOnChange: false);
            builder.Configuration.AddJsonFile("appsettings.Watch3.json", optional: true, reloadOnChange: false);

            builder.Configuration.AddEnvironmentVariables();

            builder.Services.ConfigureHttpJsonOptions(options =>
            {
                options.SerializerOptions.TypeInfoResolverChain.Insert(0, Json.Default);
            });

            builder.Logging.AddConsole();

            builder.Services.AddRequestTimeouts();
            builder.Services.AddMemoryCache();
            builder.Services.AddValidation();

            builder.Services.Configure<DeviceConfig>(builder.Configuration.GetSection("Device"));
            builder.Services.Configure<InkyConfig>(builder.Configuration.GetSection("Inky"));
            builder.Services.Configure<KitronikConfig>(builder.Configuration.GetSection("Kitronik"));
            builder.Services.Configure<PlasmaConfig>(builder.Configuration.GetSection("Plasma"));
            builder.Services.Configure<Watch3Config>(builder.Configuration.GetSection("Watch3"));

            builder.Services.AddTransient<ObsWebsocketSession>();
            builder.Services.AddTransient<HostedHttpHandler>();
            builder.Services.AddSingleton<PushService>();
            builder.Services.AddSingleton<ObsService>();
            builder.Services.AddSingleton<FFmpegService>();
            builder.Services.AddSingleton<FFmpegRuntime>();
            builder.Services.AddSingleton<CdpBrowser>();
            builder.Services.AddSingleton<ConfigService>();
            builder.Services.AddSingleton<EnvCheckService>();
            builder.Services.AddSingleton<KitronikService>();
            builder.Services.AddSingleton<UpdateService>();

            builder.Services.AddSingleton<InkyService>();
            builder.Services.AddSingleton<InkyHardware>();

            builder.Services.AddSingleton<PlasmaService>();
            builder.Services.AddSingleton<PlasmaHardware>();

            builder.Services.AddHttpClient<HostedHttp>().AddHttpMessageHandler<HostedHttpHandler>();
            builder.Services.AddHttpClient<VapidHttp>();
            builder.Services.AddHttpClient<GithubHttp>(client =>
            {
                client.BaseAddress = new Uri("https://api.github.com/");
                client.Timeout = TimeSpan.FromSeconds(30);

                client.DefaultRequestHeaders.CacheControl = new CacheControlHeaderValue
                {
                    NoCache = true
                };

                client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue(new ProductHeaderValue(Guid.NewGuid().ToString("N"), "1.0")));
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
                client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2026-03-10");
            });

            builder.Services.AddKeyedSingleton(nameof(PushName.PushClient), builder.Configuration.GetSection("PushClient").Get<PushServiceConfig>() ?? throw new KeyNotFoundException("PushClient not found."));
            builder.Services.AddKeyedSingleton(nameof(PushName.PushUser), builder.Configuration.GetSection("PushUser").Get<PushServiceConfig>() ?? throw new KeyNotFoundException("PushUser not found."));

            if (IsDevice() || builder.Environment.IsDevelopment())
            {
                builder.Services.AddHostedService<SplitRecordFileService>();
                builder.Services.AddHostedService<MergeFileService>();
                builder.Services.AddHostedService<InkyTimedImageService>();
                builder.Services.AddHostedService<PlasmaLifecycleService>();
            }

            var app = builder.Build();

            app.UseDefaultFiles();
            app.MapStaticAssets().ShortCircuit();
            app.MapFallbackToFile("index.html");
            app.UseWebSockets();
            app.UseRequestTimeouts();

            Routes.RegisterWhipRoutes(app.MapGroup("/whip"));
            Routes.RegisterApiRoutes(app.MapGroup("/api"));

            if (IsDevice() || builder.Environment.IsDevelopment())
            {
                Routes.RegisterDeviceApiRoutes(app.MapGroup("/api/device"));
            }

            app.Lifetime.ApplicationStarted.Register(async () =>
            {
                var logger = app.Services.GetRequiredService<ILogger<Program>>();
                var config = app.Services.GetRequiredService<ConfigService>();
                logger.LogInformation("Application started in {Environment} environment. Device mode: {IsDevice}", builder.Environment.EnvironmentName, IsDevice());

                if (IsDevice() || builder.Environment.IsDevelopment())
                {
                    var browser = app.Services.GetRequiredService<CdpBrowser>();

                    var url = new UriBuilder(config.DeviceConfig.ClientHost)
                    {
                        Path = "/"
                    }.Uri;

                    var browserSession = await browser.Launch(config.DeviceConfig.Headless, "ClientProfile", 51346);
                    await browserSession.SetPermissions(["notifications"], url.GetLeftPart(UriPartial.Authority));

                    var appPage = (await browserSession.GetPages()).First();
                    await appPage.SetCookie(nameof(PushName), Enum.GetName(PushName.PushClient)!, url.ToString());
                    await appPage.Navigate(url.ToString());

                    if (app.Environment.IsDevelopment())
                    {
                        var browserSession2 = await browser.Launch(config.DeviceConfig.Headless, "UserProfile", 51347);
                        await browserSession2.SetPermissions(["notifications"], url.GetLeftPart(UriPartial.Authority));

                        var appPage2 = (await browserSession2.GetPages()).First();
                        await appPage2.SetCookie(nameof(PushName), Enum.GetName(PushName.PushUser)!, url.ToString());
                        await appPage2.Navigate(url.ToString());
                    }
                }
            });

            app.Run();
        }
    }
}