using System.Diagnostics;
using CrafterBox.Interop.FFmpeg;

namespace CrafterBox.FFmpeg
{
    [DebuggerDisplay("{_path}")]
    public sealed unsafe class FFmpegFile : IDisposable
    {
        public readonly AVFormatContext* Context;
        private readonly string _path;

        public FFmpegFile(FileInfo path)
        {
            AVFormatContext* ctx = null;
            if (FFmpegInterop.avformat_open_input(&ctx, path.FullName, null, null) < 0)
                throw new FFmpegException($"Could not open file.", path);

            if (FFmpegInterop.avformat_find_stream_info(ctx, null) < 0)
                throw new FFmpegException($"Could not find stream info.", path);

            _path = path.FullName;
            Context = ctx;
        }

        public void Dispose()
        {
            fixed (AVFormatContext** ctx = &Context)
                FFmpegInterop.avformat_close_input(ctx);
        }
    }
}