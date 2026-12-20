using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using CrafterBox.FFmpeg;

namespace CrafterBox.Interop.FFmpeg
{
    public sealed unsafe partial class FFmpegInterop
    {
        [LibraryImport($"{FFmpegService.DEP_AVUTIL}")]
        [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int av_log_set_level(FFmpegLogLevel level);
    }

    [NativeMarshalling(typeof(FFmpegLogLevelMarshaller))]
    public enum FFmpegLogLevel
    {
        AV_LOG_QUIET = -8,
        AV_LOG_PANIC = 0,
        AV_LOG_FATAL = 8,
        AV_LOG_ERROR = 16,
        AV_LOG_WARNING = 24,
        AV_LOG_INFO = 32,
        AV_LOG_VERBOSE = 40,
        AV_LOG_DEBUG = 48,
        AV_LOG_TRACE = 56
    }

    [CustomMarshaller(typeof(FFmpegLogLevel), MarshalMode.Default, typeof(FFmpegLogLevelMarshaller))]
    public static class FFmpegLogLevelMarshaller
    {
        public static int ConvertToUnmanaged(FFmpegLogLevel managed) => (int)managed;
        public static FFmpegLogLevel ConvertToManaged(int unmanaged) => (FFmpegLogLevel)unmanaged;
    }
}
