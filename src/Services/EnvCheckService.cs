using CrafterBox.Models;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace CrafterBox.Services
{
    public sealed partial class EnvCheckService
    {
        [GeneratedRegex(@"const\s+BUILD_DATE\s*=\s*'([^']*)'", RegexOptions.None, matchTimeoutMilliseconds: 5000)]
        private static partial Regex _buildDateRegex { get; }

        [GeneratedRegex(@"const\s+BUILD_ENV\s*=\s*'([^']*)'", RegexOptions.None, matchTimeoutMilliseconds: 5000)]
        private static partial Regex _buildEnvRegex { get; }

        private readonly IWebHostEnvironment _environment;

        public EnvCheckService(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        public SystemInfo GetSystemInfo(ConnectionInfo connection, string? role = null)
        {
            role ??= Program.IsDevice() ? SystemRole.Device : SystemRole.Server;
            var deviceIp = role == SystemRole.Device ? GetDeviceIp(connection) : null;
            var buildInfo = ReadBuildInfo();

            var info = new SystemInfo
            (
                Role: role,
                Url: deviceIp is null ? null : $"http://{deviceIp}:{connection.LocalPort}",
                OperatingSystem: GetDetailedOSDescription(),
                Architecture: RuntimeInformation.OSArchitecture.ToString(),
                DotNetVersion: Environment.Version.ToString(),
                AvailableMemory: GetAvailableMemory(),
                IsAot: !RuntimeFeature.IsDynamicCodeCompiled,
                BuildDate: buildInfo.Date,
                BuildEnvironment: buildInfo.Environment
            );
            return info;
        }

        private static IPAddress? GetDeviceIp(ConnectionInfo connection)
        {
            var ip = connection.LocalIpAddress;
            if (ip is { IsIPv4MappedToIPv6: true })
            {
                ip = ip.MapToIPv4();
            }

            if (ip is null || ip.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(ip) || ip.Equals(IPAddress.Any))
            {
                ip = GetLocalIPv4Address();
            }

            return ip;
        }

        private (string? Date, string? Environment) ReadBuildInfo()
        {
            try
            {
                var file = _environment.WebRootFileProvider.GetFileInfo("build-info.js");
                if (!file.Exists)
                {
                    return (null, null);
                }

                using var reader = new StreamReader(file.CreateReadStream());
                var content = reader.ReadToEnd();

                var date = _buildDateRegex.Match(content);
                var env = _buildEnvRegex.Match(content);
                return (date.Success ? date.Groups[1].Value : null, env.Success ? env.Groups[1].Value : null);
            }
            catch (IOException)
            {
                return (null, null);
            }
        }
        private static IPAddress? GetLocalIPv4Address()
        {
            var candidates = NetworkInterface.GetAllNetworkInterfaces()
                .Where(nic => nic.OperationalStatus == OperationalStatus.Up
                           && nic.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel))
                .Select(nic =>
                {
                    var properties = nic.GetIPProperties();
                    var hasGateway = properties.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any));
                    var addresses = properties.UnicastAddresses
                        .Select(u => u.Address)
                        .Where(a => a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a) && !a.ToString().StartsWith("169.254.", StringComparison.Ordinal));
                    return (hasGateway, addresses);
                })
                .OrderByDescending(c => c.hasGateway)
                .SelectMany(c => c.addresses);

            return candidates.FirstOrDefault();
        }

        private static string GetDetailedOSDescription()
        {
            if (OperatingSystem.IsWindows())
            {
                return GetWindowsName();
            }

            if (OperatingSystem.IsLinux())
            {
                return GetLinuxDistroName() ?? RuntimeInformation.OSDescription;
            }

            return RuntimeInformation.OSDescription;
        }

        private static string GetWindowsName()
        {
            var build = Environment.OSVersion.Version.Build;
            var osName = build switch
            {
                >= 22000 => "Windows 11",
                >= 10240 => "Windows 10",
                _ => RuntimeInformation.OSDescription
            };

            return $"{osName} (Build {build})";
        }

        private static string? GetLinuxDistroName()
        {
            ReadOnlySpan<string> releasePaths = ["/etc/os-release", "/usr/lib/os-release"];

            foreach (var path in releasePaths)
            {
                if (!File.Exists(path)) continue;

                foreach (var line in File.ReadAllLines(path))
                {
                    if (line.StartsWith("PRETTY_NAME=", StringComparison.OrdinalIgnoreCase))
                    {
                        return line["PRETTY_NAME=".Length..].Trim('"');
                    }
                }
            }

            return null;
        }

        private static string GetAvailableMemory()
        {
            var gcInfo = GC.GetGCMemoryInfo();
            var availableBytes = gcInfo.TotalAvailableMemoryBytes - gcInfo.MemoryLoadBytes;

            var gb = Math.Max(0, availableBytes) / (1024.0 * 1024.0 * 1024.0);
            return $"{gb:F2} GB";
        }
    }
}
