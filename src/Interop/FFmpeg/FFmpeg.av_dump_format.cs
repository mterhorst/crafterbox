using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using CrafterBox.FFmpeg;

namespace CrafterBox.Interop.FFmpeg
{
    public sealed unsafe partial class FFmpegInterop
    {
        [LibraryImport($"{FFmpegService.DEP_AVFORMAT}")]
        [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial void av_dump_format(AVFormatContext* ic,
            int index,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string url,
            int is_output);
    }
}
