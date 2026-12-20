namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class Comet : IAnimation
    {
        private const double s_ledsPerSecond = 3.0;
        private const double s_tailLength = 20.0;

        public string Description => """
            A single bright point glides slowly across the LEDs with a long, smoothly fading tail.
            Each pass uses the next palette color, and all LEDs go dark between passes.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            int numLeds = driver.NumLeds;
            double travel = numLeds + s_tailLength;
            double head = 0;
            int colorIndex = 0;
            double step = s_ledsPerSecond * IAnimation.FrameInterval;

            while (!token.IsCancellationRequested)
            {
                var color = LEDColor.Colors[colorIndex];

                for (int i = 0; i < numLeds; i++)
                {
                    double distance = head - i;
                    double brightness = 0;

                    if (distance >= -1 && distance <= s_tailLength)
                    {
                        brightness = distance < 0
                            ? 1 + distance
                            : Math.Pow(1 - distance / s_tailLength, 2);
                    }

                    driver.SetLedColor(i, new LEDColor(
                        (int)(color.Red * brightness),
                        (int)(color.Green * brightness),
                        (int)(color.Blue * brightness)));
                }

                driver.Update(sleepSeconds: IAnimation.FrameInterval);

                head += step;
                if (head >= travel)
                {
                    head = -1;
                    colorIndex = (colorIndex + 1) % LEDColor.Colors.Length;
                }
            }
        }
    }
}
