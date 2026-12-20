using CrafterBox.ImageMagick;
using System.Runtime.InteropServices;

namespace CrafterBox.Interop.ImageMagick
{
    public sealed partial class ImageMagickInterop
    {
        [LibraryImport(MagickImage.MagickWand, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool MagickExportImagePixels(nint wand,
                                                             nint x,
                                                             nint y,
                                                             nuint columns,
                                                             nuint rows,
                                                             string map,
                                                             int storage,
                                                             [In, Out] ushort[] pixels);
    }
}
