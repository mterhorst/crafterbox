using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using CrafterBox.FFmpeg;

namespace CrafterBox.Interop.FFmpeg
{
    public sealed unsafe partial class FFmpegInterop
    {
        [LibraryImport($"{FFmpegService.DEP_AVFORMAT}")]
        [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial AVInputFormat* av_find_input_format([MarshalAs(UnmanagedType.LPUTF8Str)] string short_name);
    }
}
