using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using CrafterBox.FFmpeg;

namespace CrafterBox.Interop.FFmpeg
{
    public sealed unsafe partial class FFmpegInterop
    {
        [LibraryImport($"{FFmpegService.DEP_AVFORMAT}")]
        [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int avformat_alloc_output_context2(AVFormatContext** ctx,
            AVOutputFormat* oformat,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string? format_name,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string filename);
    }
}
