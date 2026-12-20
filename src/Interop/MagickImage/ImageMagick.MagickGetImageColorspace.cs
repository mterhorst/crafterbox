using CrafterBox.ImageMagick;
using System.Runtime.InteropServices;

namespace CrafterBox.Interop.ImageMagick
{
    public sealed partial class ImageMagickInterop
    {
        [LibraryImport(MagickImage.MagickWand)]
        internal static partial ColorSpace MagickGetImageColorspace(nint wand);
    }

    /// <summary>
    /// Taken from: <see href="https://github.com/ImageMagick/ImageMagick/blob/main/MagickCore/colorspace.h"/>.
    /// </summary>
    public enum ColorSpace
    {
        Undefined,
        CMY,
        CMYK,
        Gray,
        HCL,
        HCLp,
        HSB,
        HSI,
        HSL,
        HSV,
        HWB,
        Lab,
        LCH,
        LCHab,
        LCHuv,
        Log,
        LMS,
        Luv,
        OHTA,
        Rec601YCbCr,
        Rec709YCbCr,
        RGB,
        scRGB,
        sRGB,
        Transparent,
        XyY,
        XYZ,
        YCbCr,
        YCC,
        YDbDr,
        YIQ,
        YPbPr,
        YUV,
        LinearGray,
        Jzazbz,
        DisplayP3,
        Adobe98,
        ProPhoto,
        Oklab,
        Oklch,
        CAT02LMS,
    }
}
