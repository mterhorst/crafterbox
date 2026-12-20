using CrafterBox.ImageMagick;
using System.Runtime.InteropServices;

namespace CrafterBox.Interop.ImageMagick
{
    public sealed partial class ImageMagickInterop
    {
        [LibraryImport(MagickImage.MagickWand)]
        internal static partial nint MagickRelinquishMemory(nint resource);
    }
}
