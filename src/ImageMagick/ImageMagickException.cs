using CrafterBox.Interop.ImageMagick;

namespace CrafterBox.ImageMagick
{
    public sealed class ImageMagickException : Exception
    {
        private readonly string? _message;
        private readonly MagickExceptionType _exceptionType;

        public override string Message
        {
            get
            {
                return $"{_exceptionType}: {_message}";
            }
        }

        public ImageMagickException(nint wand)
        {
            try
            {
                _message = ImageMagickInterop.MagickGetException(wand, out _exceptionType);
            }
            catch (Exception ex)
            {

            }
        }
    }
}
