using System.Runtime.InteropServices;
using CrafterBox.ImageMagick;

namespace CrafterBox.Interop.ImageMagick
{
    public sealed partial class ImageMagickInterop
    {
        [LibraryImport(MagickImage.MagickWand)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool MagickReadImageBlob(nint wand, ReadOnlySpan<byte> blob, nuint length);
    }
}
