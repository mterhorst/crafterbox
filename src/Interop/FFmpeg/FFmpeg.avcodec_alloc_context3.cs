using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using CrafterBox.FFmpeg;

namespace CrafterBox.Interop.FFmpeg
{
    public sealed unsafe partial class FFmpegInterop
    {
        [LibraryImport($"{FFmpegService.DEP_AVCODEC}")]
        [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial AVCodecContext* avcodec_alloc_context3(AVCodec* codec);
    }
}
