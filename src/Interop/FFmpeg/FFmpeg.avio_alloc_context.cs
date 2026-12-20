using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using CrafterBox.FFmpeg;

namespace CrafterBox.Interop.FFmpeg
{
    public sealed unsafe partial class FFmpegInterop
    {
        [LibraryImport($"{FFmpegService.DEP_AVFORMAT}")]
        [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial AVIOContext* avio_alloc_context(byte* buffer,
            int buffer_size,
            int write_flag,
            void* opaque,
            delegate* unmanaged[Cdecl]<void*, byte*, int, int> read_packet,
            delegate* unmanaged[Cdecl]<void*, byte*, int, int> write_packet,
            delegate* unmanaged[Cdecl]<void*, long, int, long> seek);
    }
}
