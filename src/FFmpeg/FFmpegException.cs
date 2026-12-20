using System.Text;

namespace CrafterBox.FFmpeg
{
    public sealed class FFmpegException : Exception
    {
        private readonly string _message;
        private readonly FileInfo? _file;
        private readonly string? _ffmpegError;

        public override string Message
        {
            get
            {
                var sb = new StringBuilder();
                if (_file is not null)
                {
                    sb.AppendLine($"File: {_file.FullName}");
                }
                if (_ffmpegError is not null)
                {
                    sb.AppendLine($"FFmpeg: {_ffmpegError}");
                }
                sb.AppendLine($"Message: {_message}");
                return sb.ToString();
            }
        }

        public FFmpegException(string message)
        {
            _message = message;
        }

        public FFmpegException(string message, FileInfo file) : base(message)
        {
            _message = message;
            _file = file;
        }

        public FFmpegException(string message, FileInfo file, string ffmpegError) : base(message)
        {
            _message = message;
            _file = file;
            _ffmpegError = ffmpegError;
        }
    }
}