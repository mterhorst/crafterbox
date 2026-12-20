using System.Runtime.InteropServices;

namespace CrafterBox.Interop.FFmpeg
{
    public struct AVRational
    {
        public int num;
        public int den;
    }

    [StructLayout(LayoutKind.Sequential)] public struct AVClass { }
    [StructLayout(LayoutKind.Sequential)] public struct AVProgram { }
    [StructLayout(LayoutKind.Sequential)] public struct AVChapter { }
    [StructLayout(LayoutKind.Sequential)] public struct AVFormatpublic { }
    [StructLayout(LayoutKind.Sequential)] public struct AVIOContext { }
    [StructLayout(LayoutKind.Sequential)] public struct AVDictionary { }
    [StructLayout(LayoutKind.Sequential)] public struct AVCodec { }
    [StructLayout(LayoutKind.Sequential)] public struct AVBitStreamFilter { }
    [StructLayout(LayoutKind.Sequential)] public struct AVBSFContext { }
    [StructLayout(LayoutKind.Sequential)] public struct SwsContext { }
    [StructLayout(LayoutKind.Sequential)] public struct SwsFilter { }
    [StructLayout(LayoutKind.Sequential)] public struct AVBufferRef { }
    [StructLayout(LayoutKind.Sequential)] public struct AVCodecTag { }
    [StructLayout(LayoutKind.Sequential)] public struct AVDeviceInfoList { }
    [StructLayout(LayoutKind.Sequential)] public struct AVDeviceCapabilitiesQuery { }
    [StructLayout(LayoutKind.Sequential)] public struct AVInputFormat { }
    [StructLayout(LayoutKind.Sequential)] public struct AVChannelLayout { }
    [StructLayout(LayoutKind.Sequential)] public struct AVStreamGroup { }
    [StructLayout(LayoutKind.Sequential)] public struct AVCodecContext { }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct AVFormatContext
    {
        public AVClass* av_class;
        public AVInputFormat* iformat;
        public AVOutputFormat* oformat;
        public void* priv_data;
        public AVIOContext* pb;
        public int ctx_flags;
        public uint nb_streams;
        public AVStream** streams;
        public uint nb_stream_groups;
        public AVStreamGroup** stream_groups;
        public uint nb_chapters;
        public AVChapter** chapters;
        public byte* url;
        public long start_time;
        public long duration;
        public long bit_rate;
        public uint packet_size;
        public int max_delay;
        public int flags;
        public long probesize;
        public long max_analyze_duration;
        public byte* key;
        public int keylen;
        public uint nb_programs;
        public AVProgram** programs;
        public AVCodecID video_codec_id;
        public AVCodecID audio_codec_id;
        public AVCodecID subtitle_codec_id;
        public AVDictionary* metadata;
        public long start_time_realtime;
        public int fps_probe_size;
        public int error_recognition;
        public AVIOInterruptCB interrupt_callback;
        public int debug;
        public int max_streams;
        public uint max_index_size;
        public uint max_picture_buffer;
        public long max_interleave_delta;
        public int max_ts_probe;
        public int max_chunk_duration;
        public int max_chunk_size;
        public int max_probe_packets;
        public int strict_std_compliance;
        public int event_flags;
        public int avoid_negative_ts;
        public int audio_preload;
        public int use_wallclock_as_timestamps;
        public int skip_estimate_duration_from_pts;
        public int avio_flags;
        public AVDurationEstimationMethod duration_estimation_method;
        public long skip_initial_bytes;
        public uint correct_ts_overflow;
        public int seek2any;
        public int flush_packets;
        public int probe_score;
        public int format_probesize;
        public byte* codec_whitelist;
        public byte* format_whitelist;
        public byte* protocol_whitelist;
        public byte* protocol_blacklist;
        public int io_repositioned;
        public AVCodec* video_codec;
        public AVCodec* audio_codec;
        public AVCodec* subtitle_codec;
        public AVCodec* data_codec;
        public int metadata_header_padding;
        public void* opaque;
        public delegate* unmanaged[Cdecl]<void*, int, void*, int, int> control_message_cb;
        public long output_ts_offset;
        public byte* dump_separator;
        public delegate* unmanaged[Cdecl]<AVFormatContext*, AVIOContext**, byte*, int, AVDictionary**, int> io_open;
        public delegate* unmanaged[Cdecl]<AVFormatContext*, AVIOContext*, void> io_close2;
        public long duration_probesize;
    }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct AVOutputFormat
    {
        public byte* name;
        public byte* long_name;
        public byte* help;
        public byte* mime_type;
        public byte* extensions;
        public AVCodecID audio_codec;
        public AVCodecID video_codec;
        public AVCodecID subtitle_codec;
        public int flags;
        public AVCodecTag** codec_tag;
        public AVClass* priv_class;
        public AVOutputFormat* next;
        public int priv_data_size;
        public delegate* unmanaged[Cdecl]<AVFormatContext*, int> write_header;
        public delegate* unmanaged[Cdecl]<AVFormatContext*, AVPacket*, int> write_packet;
        public delegate* unmanaged[Cdecl]<AVFormatContext*, int> write_trailer;
        public delegate* unmanaged[Cdecl]<AVFormatContext*, AVPacket*, AVPacket*, int, int> interleave_packet;
        public delegate* unmanaged[Cdecl]<AVCodecID, int, int> query_codec;
        public delegate* unmanaged[Cdecl]<AVFormatContext*, int, long*, long*, void> get_output_timestamp;
        public delegate* unmanaged[Cdecl]<AVFormatContext*, int, void*, nint, int> control_message;
        public delegate* unmanaged[Cdecl]<AVFormatContext*, int, AVFrame**, uint, int> write_uncoded_frame;
        public delegate* unmanaged[Cdecl]<AVFormatContext*, AVDeviceInfoList*, int> get_device_list;
        public delegate* unmanaged[Cdecl]<AVFormatContext*, AVDeviceCapabilitiesQuery*, int> create_device_capabilities;
        public delegate* unmanaged[Cdecl]<AVFormatContext*, AVDeviceCapabilitiesQuery*, int> free_device_capabilities;
        public AVCodecID data_codec;
        public delegate* unmanaged[Cdecl]<AVFormatContext*, int> init;
        public delegate* unmanaged[Cdecl]<AVFormatContext*, void> deinit;
        public delegate* unmanaged[Cdecl]<AVFormatContext*, AVPacket*, int> check_bitstream;
    }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct AVIOInterruptCB
    {
        public delegate* unmanaged[Cdecl]<void*, int> callback;
        public void* opaque;
    }

    /// <summary>
    /// Estimation method for duration.
    /// </summary>
    public enum AVDurationEstimationMethod
    {
        AVFMT_DURATION_FROM_PTS,
        AVFMT_DURATION_FROM_STREAM,
        AVFMT_DURATION_FROM_BITRATE
    }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct AVStream
    {
        public AVClass* av_class;
        public int index;
        public int id;
        public AVCodecParameters* codecpar;
        public void* priv_data;
        public AVRational time_base;
        public long start_time;
        public long duration;
        public long nb_frames;
        public int disposition;
        public int discard;
        public AVRational sample_aspect_ratio;
        public AVDictionary* metadata;
        public AVRational avg_frame_rate;
        public AVPacket* attached_pic;
        public int event_flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct AVCodecParameters
    {
        public AVMediaType codec_type;
        public AVCodecID codec_id;
        public uint codec_tag;
        public byte* extradata;
        public int extradata_size;
        public AVPacketSideData* coded_side_data;
        public int nb_coded_side_data;
        public int format;
        public long bit_rate;
        public int bits_per_coded_sample;
        public int bits_per_raw_sample;
        public int profile;
        public int level;
        public int width;
        public int height;
        public AVRational sample_aspect_ratio;
        public AVRational framerate;
        public int field_order;
        public int color_range;
        public int color_primaries;
        public int color_trc;
        public int color_space;
        public int chroma_location;
        public int video_delay;
        public AVChannelLayout channel_layout;
        public int sample_rate;
        public int block_align;
        public int frame_size;
        public int initial_padding;
        public int trailing_padding;
        public int seek_preroll;
        public int alpha_mode;
    }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct AVPacket
    {
        public AVBufferRef* buf;
        public long pts;
        public long dts;
        public byte* data;
        public int size;
        public int stream_index;
        public int flags;
        public AVPacketSideData* side_data;
        public int side_data_elems;
        public long duration;
        public long pos;
        private readonly void* opaque;
        private readonly AVBufferRef* opaque_ref;
        public AVRational time_base;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct AVPacketSideData { }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct AVFrame
    {
        public byte*[] data;
        public fixed int linesize[8];
        public byte** extended_data;
        public int width;
        public int height;
        public int nb_samples;
        public int format;
        public int key_frame;
        public AVPictureType pict_type;
        public AVRational sample_aspect_ratio;
        public long pts;
        public long pkt_dts;
        public AVRational time_base;
        public int coded_picture_number;
        public int display_picture_number;
        public int quality;
        public void* opaque;
        public fixed ulong error[8];
        public int repeat_pict;
        public int interlaced_frame;
        public int top_field_first;
        public int palette_has_changed;
        public long pkt_pos;
        public long pkt_duration;
        public AVDictionary* metadata;
        public int decode_error_flags;
        public int channels;
        public int pkt_size;
        public AVBufferRef** buf;
        public AVBufferRef** extended_buf;
        public int nb_extended_buf;
    }

    /// <summary>This is a partial list of codecs. For a full list, see libavcodec/codec_id.h</summary>
    public enum AVCodecID
    {
        AV_CODEC_ID_NONE,
        AV_CODEC_ID_H264 = 27,
        AV_CODEC_ID_HEVC = 173,
        AV_CODEC_ID_AV1 = 201,
        AV_CODEC_ID_VP9 = 167,
        AV_CODEC_ID_AAC = 86018,
        AV_CODEC_ID_MP3 = 86016,
        AV_CODEC_ID_OPUS = 86042,
        AV_CODEC_ID_FLAC = 86028,
    }

    /// <summary>This is a partial list of pixel formats. For a full list, see libavutil/pixfmt.h</summary>
    public enum AVPixelFormat
    {
        AV_PIX_FMT_NONE = -1,
        AV_PIX_FMT_YUV420P,
        AV_PIX_FMT_YUYV422,
        AV_PIX_FMT_RGB24,
        AV_PIX_FMT_BGR24,
        AV_PIX_FMT_YUV422P,
        AV_PIX_FMT_YUV444P,
        AV_PIX_FMT_YUV410P,
        AV_PIX_FMT_YUV411P,
        AV_PIX_FMT_GRAY8,
        AV_PIX_FMT_MONOWHITE,
        AV_PIX_FMT_MONOBLACK,
        AV_PIX_FMT_PAL8,
        AV_PIX_FMT_YUVJ420P,
        AV_PIX_FMT_YUVJ422P,
        AV_PIX_FMT_YUVJ444P,
        AV_PIX_FMT_UYVY422,
        AV_PIX_FMT_UYYVYY411,
        AV_PIX_FMT_BGR8,
        AV_PIX_FMT_BGR4,
        AV_PIX_FMT_BGR4_BYTE,
        AV_PIX_FMT_RGB8,
        AV_PIX_FMT_RGB4,
        AV_PIX_FMT_RGB4_BYTE,
        AV_PIX_FMT_NV12,
        AV_PIX_FMT_NV21
    }

    public enum AVMediaType
    {
        AVMEDIA_TYPE_UNKNOWN = -1,
        AVMEDIA_TYPE_VIDEO,
        AVMEDIA_TYPE_AUDIO,
        AVMEDIA_TYPE_DATA,
        AVMEDIA_TYPE_SUBTITLE,
        AVMEDIA_TYPE_ATTACHMENT,
        AVMEDIA_TYPE_NB
    }

    public enum AVRounding
    {
        AV_ROUND_ZERO = 0,
        AV_ROUND_INF = 1,
        AV_ROUND_DOWN = 2,
        AV_ROUND_UP = 3,
        AV_ROUND_NEAR_INF = 5,
        AV_ROUND_PASS_MINMAX = 8192,
    }

    public enum AVPictureType
    {
        /// <summary>Undefined</summary>
        AV_PICTURE_TYPE_NONE = 0,
        /// <summary>Intra</summary>
        AV_PICTURE_TYPE_I,
        /// <summary>Predicted</summary>
        AV_PICTURE_TYPE_P,
        /// <summary>Bi-dir predicted.</summary>
        AV_PICTURE_TYPE_B,
        /// <summary>S(GMC)-VOP MPEG4.</summary>
        AV_PICTURE_TYPE_S,
        /// <summary>Switching Intra.</summary>
        AV_PICTURE_TYPE_SI,
        /// <summary>Switching Predicted.</summary>
        AV_PICTURE_TYPE_SP,
        /// <summary>BI type.</summary>
        AV_PICTURE_TYPE_BI,
    }
}
