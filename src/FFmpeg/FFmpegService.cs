using System.Runtime.InteropServices;
using CrafterBox.Interop.FFmpeg;

namespace CrafterBox.FFmpeg
{
    public sealed unsafe class FFmpegService
    {
        public const string FFmpegExe = "ffmpeg.exe";

#if WINDOWS
        public const string DEP_AVCODEC = "avcodec-62.dll";
        public const string DEP_AVDEVICE = "avdevice-62.dll";
        public const string DEP_AVFILTER = "avfilter-11.dll";
        public const string DEP_AVFORMAT = "avformat-62.dll";
        public const string DEP_AVUTIL = "avutil-60.dll";
        public const string DEP_SWRESAMPLE = "swresample-6.dll";
        public const string DEP_SWSCALE = "swscale-9.dll";
#elif LINUX
        public const string DEP_AVCODEC = "libavcodec.so.61";
        public const string DEP_AVDEVICE = "libavdevice.so.61";
        public const string DEP_AVFILTER = "libavfilter.so.10";
        public const string DEP_AVFORMAT = "libavformat.so.61";
        public const string DEP_AVUTIL = "libavutil.so.59";
        public const string DEP_SWRESAMPLE = "libswresample.so.5";
        public const string DEP_SWSCALE = "libswscale.so.8";
#endif

        /// <summary>AVFMT_NOFILE = 0x0001</summary>
        public const int AVFMT_NOFILE = 0x1;
        /// <summary>AVIO_FLAG_WRITE = 2</summary>
        public const int AVIO_FLAG_WRITE = 0x2;
        /// <summary>AV_ERROR_MAX_STRING_SIZE = 64</summary>
        public const int AV_ERROR_MAX_STRING_SIZE = 0x40;

        private readonly FFmpegRuntime _ffmpeg;
        private readonly ILogger<FFmpegService> _logger;

        public FFmpegService(FFmpegRuntime ffmpeg, ILogger<FFmpegService> logger)
        {
            _ffmpeg = ffmpeg;
            _logger = logger;
        }

        public FileInfo Append(IEnumerable<FileInfo> orderedFiles)
        {
            if (!_ffmpeg.IsAvailable)
            {
                throw _ffmpeg.Exception;
            }

            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(orderedFiles.Count());

            _logger.LogInformation("Starting append operation for {FileCount} files: {Files}", orderedFiles.Count(), string.Join(", ", orderedFiles.Select(x => x.FullName)));

            int err;
            var output = new FileInfo(Path.GetTempFileName());
            AVFormatContext* outputCtx = null;

            try
            {
                if ((err = FFmpegInterop.avformat_alloc_output_context2(&outputCtx, null, "mpegts", output.FullName)) < 0)
                {
                    throw new FFmpegException("Unable to allocate output format context.", output, FindError(err));
                }

                using (var firstFile = new FFmpegFile(orderedFiles.First()))
                {
                    for (int i = 0; i < firstFile.Context->nb_streams; i++)
                    {
                        AVStream* inStream = firstFile.Context->streams[i];
                        AVStream* outStream = FFmpegInterop.avformat_new_stream(outputCtx, null);
                        if (outStream == null)
                            throw new FFmpegException("Failed to allocate output stream.");

                        FFmpegInterop.avcodec_parameters_copy(outStream->codecpar, inStream->codecpar);
                        outStream->codecpar->codec_tag = 0;
                    }
                }

                if ((outputCtx->oformat->flags & AVFMT_NOFILE) == 0)
                {
                    AVIOContext* ioCtx;
                    if ((err = FFmpegInterop.avio_open(&ioCtx, output.FullName, AVIO_FLAG_WRITE)) < 0)
                    {
                        throw new FFmpegException($"Could not open output file.", output, FindError(err));
                    }
                    outputCtx->pb = ioCtx;
                }

                if ((err = FFmpegInterop.avformat_write_header(outputCtx, null)) < 0)
                {
                    throw new FFmpegException($"Could not write header to output file.", output, FindError(err));
                }

                long* stream_next_dts = (long*)NativeMemory.Alloc(outputCtx->nb_streams, sizeof(long));
                for (int i = 0; i < outputCtx->nb_streams; i++)
                {
                    stream_next_dts[i] = 0;
                }

                foreach (var file in orderedFiles)
                {
                    using var ffmpegFile = new FFmpegFile(file);
                    AVFormatContext* inputCtx = ffmpegFile.Context;
                    AVPacket* packet = FFmpegInterop.av_packet_alloc();

                    long[] stream_last_dts_in_file = new long[inputCtx->nb_streams];

                    while (FFmpegInterop.av_read_frame(inputCtx, packet) >= 0)
                    {
                        if (packet->stream_index >= outputCtx->nb_streams)
                        {
                            FFmpegInterop.av_packet_unref(packet);
                            continue;
                        }

                        AVStream* inStream = inputCtx->streams[packet->stream_index];
                        AVStream* outStream = outputCtx->streams[packet->stream_index];

                        packet->pts = FFmpegInterop.av_rescale_q_rnd(packet->pts, inStream->time_base, outStream->time_base, AVRounding.AV_ROUND_NEAR_INF | AVRounding.AV_ROUND_PASS_MINMAX);
                        packet->dts = FFmpegInterop.av_rescale_q_rnd(packet->dts, inStream->time_base, outStream->time_base, AVRounding.AV_ROUND_NEAR_INF | AVRounding.AV_ROUND_PASS_MINMAX);
                        packet->duration = FFmpegInterop.av_rescale_q(packet->duration, inStream->time_base, outStream->time_base);

                        // Add the offset
                        packet->pts += stream_next_dts[packet->stream_index];
                        packet->dts += stream_next_dts[packet->stream_index];

                        // Track the last dts for this stream within the current file
                        stream_last_dts_in_file[packet->stream_index] = packet->dts + packet->duration;

                        packet->pos = -1;

                        if ((err = FFmpegInterop.av_interleaved_write_frame(outputCtx, packet)) < 0)
                        {
                            throw new FFmpegException("Failed to write frame for file.", output, FindError(err));
                        }

                        FFmpegInterop.av_packet_unref(packet);
                    }

                    for (int i = 0; i < outputCtx->nb_streams; i++)
                    {
                        if (stream_last_dts_in_file[i] > stream_next_dts[i])
                        {
                            stream_next_dts[i] = stream_last_dts_in_file[i];
                        }
                    }

                    FFmpegInterop.av_packet_free(&packet);
                }

                NativeMemory.Free(stream_next_dts);

                FFmpegInterop.av_write_trailer(outputCtx);

                return output;
            }
            catch (Exception ex)
            {
                throw;
            }
            finally
            {
                if (outputCtx is not null)
                {
                    if ((outputCtx->oformat->flags & AVFMT_NOFILE) == 0 && outputCtx->pb != null)
                        FFmpegInterop.avio_closep(&outputCtx->pb);

                    FFmpegInterop.avformat_free_context(outputCtx);
                }
            }
        }

        private static string FindError(int err)
        {
            var buffer = NativeMemory.Alloc(AV_ERROR_MAX_STRING_SIZE);
            try
            {
                FFmpegInterop.av_strerror(err, (byte*)buffer, AV_ERROR_MAX_STRING_SIZE);
                var str = Marshal.PtrToStringUTF8((nint)buffer);
                return string.IsNullOrWhiteSpace(str) ? $"Unknown FFmpeg error ({err})" : str;
            }
            finally
            {
                NativeMemory.Free(buffer);
            }
        }
    }
}