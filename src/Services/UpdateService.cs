using CrafterBox.Http;
using CrafterBox.Models.Github;
using System.Buffers;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace CrafterBox.Services
{
    public sealed class UpdateService
    {
        public static readonly Version ApplicationVersion = Assembly.GetEntryAssembly()?.GetName().Version
            ?? Assembly.GetExecutingAssembly().GetName().Version
            ?? new Version(1, 0, 0, 0);

        public bool IsUpdating { get; private set; }
        public IList<string> UpdateErrors { get; private set; } = [];
        public int Progress { get; private set; }

        private Task<GithubRelease?>? _latestReleaseTask;
        private readonly GithubHttp _github;

        private readonly string _os = Environment.OSVersion.Platform switch
        {
            PlatformID.Win32NT => "win",
            PlatformID.Unix => "linux",
            _ => ""
        };

        private readonly string _arch = Enum.GetName(RuntimeInformation.OSArchitecture) ?? "";

        private string _platformArch => $"{_os}-{_arch}";

        public UpdateService(GithubHttp github)
        {
            _github = github;
        }

        public async Task<(bool IsAvailable, GithubRelease? Release, Version? NewVersion)> CheckForUpdatesAsync(CancellationToken token = default)
        {
            if (IsUpdating)
                return (false, null, null);

            var latestRelease = await _github.GetLatestRelease(token);
            _latestReleaseTask = Task.FromResult<GithubRelease?>(latestRelease);
            if (latestRelease is null)
                return (false, null, null);

            var cleanVersionTag = latestRelease.TagName?.TrimStart('v', 'V');
            if (!Version.TryParse(cleanVersionTag, out var version))
                return (false, latestRelease, null);

            var isAvailable = version > ApplicationVersion;
            return (isAvailable, latestRelease, version);
        }

        public async Task<bool> DoUpdate(CancellationToken token = default)
        {
            if (IsUpdating)
                return false;

            IsUpdating = true;
            UpdateErrors.Clear();
            Progress = 0;

            var progress = new Progress<int>(value => Progress = value);

            try
            {
                var updateFile = await PrepareUpdate(progress, token);
                ExecuteUpdate(updateFile);
                return true;
            }
            catch (Exception ex)
            {
                UpdateErrors.Add(ex.Message);
                return false;
            }
            finally
            {
                IsUpdating = false;
            }
        }

        private async Task<FileInfo> PrepareUpdate(IProgress<int> progress, CancellationToken token)
        {
            progress.Report(1);

            var updateFile = await DownloadUpdate(progress, token)
                ?? throw new Exception("DownloadFailed");

            if (!await CompareHashWithRemote(updateFile, token))
                throw new Exception("HashCompareFailed");

            progress.Report(100);

            return updateFile;
        }

        private void ExecuteUpdate(FileInfo updateFile)
        {
            var processPath = Environment.ProcessPath;
            if (processPath is null)
                return;

            try
            {
                var pid = Environment.ProcessId;
                var orgPath = new FileInfo(processPath);
                var orgNewName = $"{orgPath.Name}.dead";
                var updatePath = updateFile;
                var updateNewName = orgPath.Name;

                ProcessStartInfo startInfo;

                if (OperatingSystem.IsWindows())
                {
                    var script = string.Format(s_windowsScript, pid, orgPath.FullName, orgNewName, updatePath.FullName, updateNewName);

                    startInfo = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = $"-ExecutionPolicy Bypass -Command \"{script.Replace("\"", "\\\"")}\"",
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        WorkingDirectory = AppContext.BaseDirectory
                    };
                }
                else if (OperatingSystem.IsLinux())
                {
                    var script = string.Format(s_linuxScript, pid, orgPath.FullName, updatePath.FullName);

                    startInfo = new ProcessStartInfo
                    {
                        FileName = "/bin/sh",
                        Arguments = $"-c \"{script.Replace("\"", "\\\"")}\"",
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        WorkingDirectory = AppContext.BaseDirectory
                    };
                }
                else
                {
                    return;
                }

                using var process = new Process
                {
                    StartInfo = startInfo
                };

                process.Start();
            }
            catch
            {
                return;
            }
        }

        private async Task<FileInfo?> DownloadUpdate(IProgress<int> progress, CancellationToken token)
        {
            var latestRelease = await GetLatestRelease(token);
            if (latestRelease is null)
                return null;

            if (latestRelease.Assets.FirstOrDefault(x => x.Name.Contains(_platformArch, StringComparison.OrdinalIgnoreCase)) is not { } updateAsset)
                return null;

            try
            {
                using var updateStream = await _github.DownloadAssetAsStream(updateAsset, token);

                var updateFileName = new FileInfo(Path.Combine(AppContext.BaseDirectory, $"{updateAsset.Name}.update"));

                if (updateFileName.Exists)
                    updateFileName.Delete();

                await SaveToFileWithProgress(updateStream, updateFileName, updateAsset.Size, progress, token);

                return updateFileName;
            }
            catch
            {
                return null;
            }
        }

        private async Task SaveToFileWithProgress(Stream stream, FileInfo filePath, long totalBytes, IProgress<int> progress, CancellationToken token)
        {
            var downloadedBytes = 0L;

            using var progressCts = CancellationTokenSource.CreateLinkedTokenSource(token);

            var progressTask = Task.Run(async () =>
            {
                while (!progressCts.Token.IsCancellationRequested)
                {
                    if (totalBytes > 0)
                    {
                        progress.Report((int)Math.Round((double)(100 * downloadedBytes) / totalBytes));
                    }
                    await Task.Delay(TimeSpan.FromMilliseconds(100), progressCts.Token);
                }
            }, progressCts.Token);

            var options = new FileStreamOptions
            {
                Mode = FileMode.CreateNew,
                Access = FileAccess.Write,
                Options = FileOptions.Asynchronous,
                BufferSize = 0,
                PreallocationSize = totalBytes
            };

            await using var updateFile = new FileStream(filePath.FullName, options);

            var buffer = ArrayPool<byte>.Shared.Rent(4096);
            try
            {
                int bytesRead;
                while ((bytesRead = await stream.ReadAsync(new Memory<byte>(buffer), token)) != 0)
                {
                    await updateFile.WriteAsync(new ReadOnlyMemory<byte>(buffer, 0, bytesRead), token);
                    downloadedBytes += bytesRead;
                }
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }

            progressCts.Cancel();

            try
            {
                await progressTask;
            }
            catch (OperationCanceledException)
            {
                // Expected when stopping progress task
            }
        }

        private Task<GithubRelease?> GetLatestRelease(CancellationToken token)
        {
            async Task<GithubRelease?> FetchLatestReleaseAsync(CancellationToken token)
            {
                try
                {
                    return await _github.GetLatestRelease(token);
                }
                catch
                {
                    return null;
                }
            }

            return _latestReleaseTask ??= FetchLatestReleaseAsync(token);
        }

        private async Task<bool> CompareHashWithRemote(FileInfo file, CancellationToken token)
        {
            var localHash = await GetLocalHash(file, token);
            var remoteHash = await GetRemoteHash(token);

            if (localHash is null || remoteHash is null)
                return false;

            return string.Equals(localHash, remoteHash, StringComparison.OrdinalIgnoreCase);
        }

        private async Task<string?> GetLocalHash(FileInfo file, CancellationToken token)
        {
            await using var fileStream = file.OpenRead();

            if (fileStream.Length == 0)
                return null;

            var buffer = ArrayPool<byte>.Shared.Rent(4096);
            try
            {
                int bytesRead;
                using var hashAlgorithm = SHA256.Create();
                while ((bytesRead = await fileStream.ReadAsync(buffer, token)) != 0)
                {
                    hashAlgorithm.TransformBlock(buffer, 0, bytesRead, buffer, 0);
                }

                hashAlgorithm.TransformFinalBlock(buffer, 0, bytesRead);

                if (hashAlgorithm.Hash is not { } fileHash)
                    return null;

                return Convert.ToHexString(fileHash);
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }
        }

        private async Task<string?> GetRemoteHash(CancellationToken token)
        {
            var latestRelease = await GetLatestRelease(token);
            if (latestRelease is null)
                return null;

            var updateAsset = latestRelease.Assets.FirstOrDefault(x =>
                x.Name.Contains(_platformArch, StringComparison.OrdinalIgnoreCase));

            if (updateAsset is null)
                return null;

            const string sha256Prefix = "sha256:";

            if (string.IsNullOrWhiteSpace(updateAsset.Digest))
                return null;

            if (!updateAsset.Digest.StartsWith(sha256Prefix, StringComparison.OrdinalIgnoreCase))
                return null;

            return updateAsset.Digest[sha256Prefix.Length..];
        }

        private const string s_windowsScript =
            "Wait-Process -Id {0}; " +
            "$orgPath = '{1}'; " +
            "$orgNewName = '{2}'; " +
            "$orgFileInfo = Rename-Item $orgPath -NewName $orgNewName -PassThru; " +
            "$updatePath = '{3}'; " +
            "$updateNewName = '{4}'; " +
            "Rename-Item $updatePath -NewName $updateNewName; " +
            "Remove-Item $orgFileInfo.FullName -ErrorAction SilentlyContinue; " +
            "Start-Process $orgPath";

        private const string s_linuxScript =
            "while kill -0 {0} 2>/dev/null; do sleep 0.2; done; " +
            "chmod +x '{2}'; " +
            "mv -f '{2}' '{1}'; " +
            "exec '{1}'";
    }
}