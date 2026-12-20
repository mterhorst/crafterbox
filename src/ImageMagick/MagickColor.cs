namespace CrafterBox.ImageMagick
{
    public sealed record MagickColor(ushort R, ushort G, ushort B, ushort A = 65535)
    {
        public static MagickColor Black => new(0, 0, 0);
        public static MagickColor White => new(65535, 65535, 65535);
        public static MagickColor Red => new(65535, 0, 0);
        public static MagickColor Green => new(0, 65535, 0);
        public static MagickColor Blue => new(0, 0, 65535);
        public static MagickColor Yellow => new(65535, 65535, 0);

        public static MagickColor FromRgb(byte r, byte g, byte b)
        {
            return new MagickColor((ushort)(r * 257), (ushort)(g * 257), (ushort)(b * 257));
        }

        public static MagickColor FromRgba(byte r, byte g, byte b, byte a)
        {
            return new MagickColor((ushort)(r * 257), (ushort)(g * 257), (ushort)(b * 257), (ushort)(a * 257));
        }

        public static MagickColor FromRgb16(ushort r, ushort g, ushort b)
        {
            return new MagickColor(r, g, b);
        }

        public static MagickColor FromRgba16(ushort r, ushort g, ushort b, ushort a)
        {
            return new MagickColor(r, g, b, a);
        }
    }
}
