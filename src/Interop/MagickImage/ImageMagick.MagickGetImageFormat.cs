using CrafterBox.ImageMagick;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace CrafterBox.Interop.ImageMagick
{
    public sealed partial class ImageMagickInterop
    {
        [LibraryImport(MagickImage.MagickWand)]
        internal static partial MagickFormat MagickGetImageFormat(nint wand);
    }

    [NativeMarshalling(typeof(MagickFormatMarshaller))]

    public enum MagickFormat
    {
        Unknown,
        Png,
        Jpeg,
        Jpg,
        Webp,
    }

    [CustomMarshaller(typeof(MagickFormat), MarshalMode.Default, typeof(MagickFormatMarshaller))]
    public static class MagickFormatMarshaller
    {
        public static MagickFormat ConvertToManaged(nint unmanaged)
        {
            if (unmanaged == nint.Zero)
                return MagickFormat.Unknown;

            try
            {
                var fmt = Marshal.PtrToStringAnsi(unmanaged);
                if (string.IsNullOrEmpty(fmt))
                    return MagickFormat.Unknown;

                return Enum.TryParse(fmt, true, out MagickFormat result) ? result : MagickFormat.Unknown;
            }
            finally
            {
                ImageMagickInterop.MagickRelinquishMemory(unmanaged);
            }
        }
        public static nint ConvertToUnmanaged(MagickFormat managed) => throw new NotSupportedException();
    }
}
