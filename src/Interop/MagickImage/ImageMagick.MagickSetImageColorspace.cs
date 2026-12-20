using CrafterBox.ImageMagick;
using System.Runtime.InteropServices;

namespace CrafterBox.Interop.ImageMagick
{
    public sealed partial class ImageMagickInterop
    {
        [LibraryImport(MagickImage.MagickWand)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool MagickSetImageColorspace(nint wand, ColorSpace colorspace);
    }
}
