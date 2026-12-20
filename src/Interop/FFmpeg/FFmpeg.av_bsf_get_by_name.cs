using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using CrafterBox.FFmpeg;

namespace CrafterBox.Interop.FFmpeg
{
    public sealed unsafe partial class FFmpegInterop
    {
        [LibraryImport($"{FFmpegService.DEP_AVCODEC}")]
        [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial AVBitStreamFilter* av_bsf_get_by_name([MarshalAs(UnmanagedType.LPUTF8Str)] string name);
    }
}
