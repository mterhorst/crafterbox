using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using CrafterBox.FFmpeg;

namespace CrafterBox.Interop.FFmpeg
{
    public sealed unsafe partial class FFmpegInterop
    {
        [LibraryImport($"{FFmpegService.DEP_SWSCALE}")]
        [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int sws_scale(SwsContext* c,
            byte*[] srcSlice,
            int[] srcStride,
            int srcSliceY,
            int srcSliceH,
            byte*[] dst,
            int[] dstStride);
    }
}
