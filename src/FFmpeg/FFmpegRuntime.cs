using System.Diagnostics.CodeAnalysis;
using CrafterBox.Interop.FFmpeg;

namespace CrafterBox.FFmpeg
{
    public sealed class FFmpegRuntime
    {
        [MemberNotNullWhen(false, nameof(Exception))]
        public bool IsAvailable => Exception is null;
        public Exception? Exception { get; private set; }

        private readonly ILogger<FFmpegRuntime> _logger;

        public FFmpegRuntime(ILogger<FFmpegRuntime> logger)
        {
            _logger = logger;

            Initialize();
        }

        public void Initialize()
        {
            Exception = null;
            try
            {
                if (OperatingSystem.IsWindows())
                {
                    var resolver = new ExecutablePathResolver([FFmpegService.FFmpegExe]);
                    if (!resolver.TryGetPath(FFmpegService.FFmpegExe, out _))
                    {
                        throw new FFmpegException("FFmpeg not found in the system PATH environment variable.");
                    }
                }

                FFmpegInterop.av_log_set_level(FFmpegLogLevel.AV_LOG_DEBUG);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "FFmpegRuntime initialization failed.");
                Exception = ex;
            }
        }
    }
}
