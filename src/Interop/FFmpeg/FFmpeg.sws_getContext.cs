using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using CrafterBox.FFmpeg;

namespace CrafterBox.Interop.FFmpeg
{
    public sealed unsafe partial class FFmpegInterop
    {
        [LibraryImport($"{FFmpegService.DEP_SWSCALE}")]
        [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial SwsContext* sws_getContext(int srcW,
            int srcH,
            AVPixelFormat srcFormat,
            int dstW,
            int dstH,
            AVPixelFormat dstFormat,
            int flags,
            SwsFilter* srcFilter,
            SwsFilter* dstFilter,
            double* param);
    }
}
