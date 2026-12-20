namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class Breathing : IAnimation
    {
        public string Description => """
            All LEDs fade in and out together in a random palette color. Each breath uses a new random color.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                LEDColor color = LEDColor.Random();

                // Fade in: brightness 0 → 255
                for (int b = 0; b <= 255 && !token.IsCancellationRequested; b++)
                {
                    for (int i = 0; i < driver.NumLeds; i++)
                        driver.SetLedColor(i, new LEDColor(
                            color.Red * b / 255,
                            color.Green * b / 255,
                            color.Blue * b / 255));

                    driver.Update(sleepSeconds: IAnimation.FrameInterval / 8);
                }

                // Fade out: brightness 255 → 0
                for (int b = 255; b >= 0 && !token.IsCancellationRequested; b--)
                {
                    for (int i = 0; i < driver.NumLeds; i++)
                        driver.SetLedColor(i, new LEDColor(
                            color.Red * b / 255,
                            color.Green * b / 255,
                            color.Blue * b / 255));

                    driver.Update(sleepSeconds: IAnimation.FrameInterval / 8);
                }
            }
        }
    }
}
