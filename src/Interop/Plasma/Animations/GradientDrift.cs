namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class GradientDrift : IAnimation
    {
        private const double s_secondsPerColor = 6.0;
        private const double s_ledOffset = 0.04;

        public string Description => """
            Slowly cross-fades every LED through the color palette, with a slight offset between
            neighboring LEDs so a soft gradient drifts across them.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            var colors = LEDColor.Colors;
            double position = 0;
            double step = IAnimation.FrameInterval / s_secondsPerColor;

            while (!token.IsCancellationRequested)
            {
                for (int i = 0; i < driver.NumLeds; i++)
                {
                    double p = (position + i * s_ledOffset) % colors.Length;
                    int index = (int)p;
                    double t = p - index;
                    t = t * t * (3 - 2 * t);

                    var from = colors[index];
                    var to = colors[(index + 1) % colors.Length];

                    driver.SetLedColor(i, new LEDColor(
                        (int)(from.Red + (to.Red - from.Red) * t),
                        (int)(from.Green + (to.Green - from.Green) * t),
                        (int)(from.Blue + (to.Blue - from.Blue) * t)));
                }

                driver.Update(sleepSeconds: IAnimation.FrameInterval);
                position = (position + step) % colors.Length;
            }
        }
    }
}
