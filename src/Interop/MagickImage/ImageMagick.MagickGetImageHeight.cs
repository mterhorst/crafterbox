using CrafterBox.ImageMagick;
using System.Runtime.InteropServices;

namespace CrafterBox.Interop.ImageMagick
{
    public sealed partial class ImageMagickInterop
    {
        [LibraryImport(MagickImage.MagickWand)]
        [return: MarshalAs(UnmanagedType.U4)]
        internal static partial uint MagickGetImageHeight(nint wand);
    }
}
