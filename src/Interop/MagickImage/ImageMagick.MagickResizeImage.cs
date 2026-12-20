using CrafterBox.ImageMagick;
using System.Runtime.InteropServices;

namespace CrafterBox.Interop.ImageMagick
{
    public sealed partial class ImageMagickInterop
    {
        [LibraryImport(MagickImage.MagickWand)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool MagickResizeImage(nint wand, nuint columns, nuint rows, int filter, double blur);
    }
}
