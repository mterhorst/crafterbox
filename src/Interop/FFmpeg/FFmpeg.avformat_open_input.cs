using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using CrafterBox.FFmpeg;

namespace CrafterBox.Interop.FFmpeg
{
    public sealed unsafe partial class FFmpegInterop
    {
        [LibraryImport($"{FFmpegService.DEP_AVFORMAT}")]
        [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int avformat_open_input(AVFormatContext** ps,
                                                      [MarshalAs(UnmanagedType.LPUTF8Str)] string? url,
                                                      AVInputFormat* fmt,
                                                      AVDictionary** options);
    }
}
