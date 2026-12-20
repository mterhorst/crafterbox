using CrafterBox.Interop.ImageMagick;
using CrafterBox.Models;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;

namespace CrafterBox.ImageMagick
{
    public sealed partial class MagickImage : IDisposable, ICloneable
    {
#if WINDOWS
        public const string MagickWand = "CORE_RL_MagickWand_.dll";
#elif LINUX
        public const string MagickWand = "libMagickWand-7.Q16.so.10";
#endif

        private const int s_filterTypeLanczos = 22;

        // 1=Char(byte), 2=Double, 3=Float, 4=Integer, 5=Long, 6=Quantum, 7=Short(ushort)
        private const int s_storageTypeShort = 7;

        private nint _wand;

        static MagickImage()
        {
            ImageMagickInterop.MagickWandGenesis();
        }

        [JsonConstructor]
        public MagickImage(DataUri dataUri)
        {
            var data = Convert.FromBase64String(dataUri.Data);

            InitWand();

            if (!ImageMagickInterop.MagickReadImageBlob(_wand, data, (nuint)data.Length))
            {
                throw new ImageMagickException(_wand);
            }
        }

        public MagickImage(byte[] data) : this(new ReadOnlySpan<byte>(data)) { }

        public MagickImage(ReadOnlySpan<byte> data)
        {
            InitWand();

            if (!ImageMagickInterop.MagickReadImageBlob(_wand, data, (nuint)data.Length))
            {
                throw new ImageMagickException(_wand);
            }
        }

        public MagickImage(string filepath)
        {
            InitWand();

            if (!ImageMagickInterop.MagickReadImage(_wand, filepath))
            {
                throw new ImageMagickException(_wand);
            }
        }

        public void Resize(uint width, uint height)
        {
            if (!ImageMagickInterop.MagickResizeImage(_wand, width, height, s_filterTypeLanczos, 1.0))
            {
                throw new ImageMagickException(_wand);
            }
        }

        public void Save(string fileName)
        {
            if (!ImageMagickInterop.MagickWriteImage(_wand, fileName))
            {
                throw new ImageMagickException(_wand);
            }
        }

        public PixelCollection GetPixels()
        {
            uint width = Width;
            uint height = Height;
            var map = "RGBA";
            var channelCount = 4;

            var pixelData = new ushort[width * height * channelCount];

            if (!ImageMagickInterop.MagickExportImagePixels(_wand, 0, 0, width, height, map, s_storageTypeShort, pixelData))
            {
                throw new ImageMagickException(_wand);
            }

            return new PixelCollection(pixelData, (int)width, (int)height, channelCount);
        }

        public DataUri DataUri => new(Format, Convert.ToBase64String(ToByteArray()));

        public uint Width => ImageMagickInterop.MagickGetImageWidth(_wand);

        public uint Height => ImageMagickInterop.MagickGetImageHeight(_wand);

        [JsonIgnore]
        public uint Depth
        {
            get => (uint)ImageMagickInterop.MagickGetImageDepth(_wand);
            set => ImageMagickInterop.MagickSetImageDepth(_wand, value);

        }

        [JsonIgnore]
        public ColorSpace ColorSpace
        {
            get => ImageMagickInterop.MagickGetImageColorspace(_wand);
            set => ImageMagickInterop.MagickSetImageColorspace(_wand, value);

        }

        [JsonIgnore]
        public MagickFormat Format => ImageMagickInterop.MagickGetImageFormat(_wand);

        public MagickImage Clone() => new(ToByteArray());

        object ICloneable.Clone() => Clone();

        public void Dispose()
        {
            if (_wand != nint.Zero)
            {
                ImageMagickInterop.DestroyMagickWand(_wand);
                _wand = nint.Zero;
            }
        }

        public byte[] ToByteArray()
        {
            var unmanagedPointer = ImageMagickInterop.MagickGetImageBlob(_wand, out nuint length);

            if (unmanagedPointer == nint.Zero)
            {
                throw new ImageMagickException(_wand);
            }

            try
            {
                var managedData = new byte[length];
                Marshal.Copy(unmanagedPointer, managedData, 0, (int)length);
                return managedData;
            }
            finally
            {
                ImageMagickInterop.MagickRelinquishMemory(unmanagedPointer);
            }
        }

        private void InitWand()
        {
            _wand = ImageMagickInterop.NewMagickWand();

            if (_wand == nint.Zero)
                throw new InvalidOperationException("Failed to create MagickWand");
        }
    }

    public sealed record PixelCollection(ushort[] Data, int Width, int Height, int ChannelCount)
    {
        public ushort this[int x, int y, int channel]
        {
            get
            {
                long index = ((y * Width) + x) * ChannelCount + channel;
                return Data[index];
            }
        }
    }
}