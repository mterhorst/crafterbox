using CrafterBox.FFmpeg;
using System.Globalization;

namespace CrafterBox.Services
{
    public sealed class MergeFileService : BackgroundService
    {
        private readonly ObsService _obs;
        private readonly FFmpegService _ffmpeg;
        private readonly ConfigService _config;
        private readonly ILogger<MergeFileService> _logger;

        public MergeFileService(ObsService obs,
                                FFmpegService ffmpeg,
                                ConfigService config,
                                ILogger<MergeFileService> logger)
        {
            _obs = obs;
            _ffmpeg = ffmpeg;
            _config = config;
            _logger = logger;
        }

        //[DebuggerStepThrough]
        protected override async Task ExecuteAsync(CancellationToken bgToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromHours(1));

            while (!bgToken.IsCancellationRequested)
            {
                var savedRecordingsDirectory = GetSavedRecordingsDirectory();
                if (!_obs.IsObsRunning || savedRecordingsDirectory is null)
                {
                    await timer.WaitForNextTickAsync(bgToken);
                    continue;
                }

                var session = await _obs.GetSession() ?? throw _obs.Exception!;

                while (!bgToken.IsCancellationRequested)
                {
                    var data = await session.RecordFileChanged(bgToken);

                    var newOutputPath = new FileInfo(data.NewOutputPath);

                    var date = DateOnly.Parse(Path.GetFileNameWithoutExtension(newOutputPath.FullName).Split(' ')[0]);

                    var filePairs = Directory.EnumerateFiles(savedRecordingsDirectory.FullName, "*", SearchOption.AllDirectories)
                        .Where(x => !x.EndsWith(data.NewOutputPath))
                        .Select(file =>
                        {
                            var fileInfo = new FileInfo(file);
                            var dt = DateTime.ParseExact(Path.GetFileNameWithoutExtension(fileInfo.Name), "yyyy-MM-dd HH-mm-ss", null, DateTimeStyles.None);
                            return (DateOnly: DateOnly.FromDateTime(dt), File: (File: fileInfo, DateTime: dt));
                        })
                        .GroupBy(x => x.DateOnly)
                        .ToDictionary(x => x.Key, x => x.Select(x => x.File).OrderByDescending(x => TimeOnly.FromDateTime(x.DateTime)));

                    foreach (var file in filePairs)
                    {
                        if (file.Value.Count() >= 2)
                        {
                            if (date == file.Key && file.Value.Count() >= 3)
                            {
                                Merge(file.Value.Skip(1).Select(x => x.File));
                            }
                            else if (date != file.Key)
                            {
                                Merge(file.Value.Select(x => x.File));
                            }
                        }
                        else
                        {
                            if (date != file.Key)
                            {
                                Complete(savedRecordingsDirectory, file.Value.ElementAt(0));
                            }
                        }
                    }

                    Cleanup(filePairs.SelectMany(x => x.Value).Where(x => x.File.Exists));
                }
            }
        }

        private void Merge(IEnumerable<FileInfo> files)
        {
            if (IsAnyFileLocked(files))
            {
                return;
            }

            try
            {
                var appendedFile = _ffmpeg.Append(files);

                var fileNameToReplace = files.Last();

                foreach (var file in files)
                {
                    file.Delete();
                    file.Refresh();
                }

                appendedFile.MoveTo(fileNameToReplace.FullName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while merging files.");
            }
        }

        private void Complete(DirectoryInfo directory, (FileInfo Info, DateTime DateTime) file)
        {
            if (IsAnyFileLocked(file.Info))
            {
                _logger.LogWarning("File is locked and cannot be completed: {FileName}", file.Info.FullName);
                return;
            }

            var newDirectoryName = $"{file.DateTime:yyyy_MM} {ISOWeek.GetWeekOfYear(file.DateTime):D2}";
            var newDirectory = new DirectoryInfo(Path.Combine(directory.FullName, newDirectoryName));

            if (!newDirectory.Exists)
            {
                _logger.LogInformation("Creating new directory: {NewDirectory}", newDirectory.FullName);
                newDirectory.Create();
            }

            _logger.LogInformation("Moving file: {SourceFile} to {NewDirectory}", file.Info.FullName, newDirectory.FullName);
            file.Info.MoveTo(Path.Combine(newDirectory.FullName, file.Info.Name));
        }

        private void Cleanup(IEnumerable<(FileInfo File, DateTime DateTime)> files)
        {
            var totalSize = files.Select(x => x.File).Select(x => x.Length).Sum();
            var maxTotalSize = GigabytesToBytes(_config.Watch3Config.StorageLimitGB);

            _logger.LogInformation("Cleanup started. Total size: {TotalSize} bytes. Max allowed: {MaxTotalSize} bytes.", totalSize, maxTotalSize);

            if (totalSize > maxTotalSize)
            {
                var bytesToRemove = totalSize - maxTotalSize;
                _logger.LogInformation("Storage limit exceeded by {BytesToRemove} bytes. Starting file deletion.", bytesToRemove);

                foreach (var file in files.OrderBy(x => x.DateTime))
                {
                    bytesToRemove -= file.File.Length;

                    _logger.LogInformation("Deleting file: {FileName}, Size: {FileSize} bytes.", file.File.FullName, file.File.Length);
                    file.File.Delete();
                    file.File.Refresh();

                    if (bytesToRemove <= 0)
                        break;
                }
                _logger.LogInformation("Cleanup completed. Storage is now within limit.");
            }
            else
            {
                _logger.LogInformation("No cleanup needed. Storage is within limit.");
            }
        }

        private DirectoryInfo? GetSavedRecordingsDirectory()
        {
            try
            {
                var savedRecordingsDir = new DirectoryInfo(_config.Watch3Config.SavedRecordingsPath);
                if (!savedRecordingsDir.Exists)
                    throw new FileNotFoundException();
                return savedRecordingsDir;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get saved recordings directory from configuration.");
                return null;
            }
        }

        private bool IsAnyFileLocked(params IEnumerable<FileInfo> files)
        {
            foreach (var file in files)
            {
                try
                {
                    using var stream = file.Open(FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                }
                catch (IOException)
                {
                    return true;
                }
            }
            return false;

        }

        private long GigabytesToBytes(double gigabytes) => (long)(gigabytes * 1024 * 1024 * 1024);
    }
}
