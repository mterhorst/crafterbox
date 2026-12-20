using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using CrafterBox.FFmpeg;

namespace CrafterBox.Interop.FFmpeg
{
    public sealed unsafe partial class FFmpegInterop
    {
        [LibraryImport($"{FFmpegService.DEP_AVUTIL}")]
        [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int av_image_alloc(byte*[] pointers,
            int[] linesizes,
            int w,
            int h,
            AVPixelFormat pix_fmt,
            int align);
    }
}
