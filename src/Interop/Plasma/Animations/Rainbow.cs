namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class Rainbow : IAnimation
    {
        private const double s_secondsPerColor = 8.0;
        private const double s_secondsPerBreath = 30.0;
        private const double s_colorsAcrossStrip = 1.0;
        private const double s_minBrightness = 0.05;
        private const double s_maxBrightness = 0.55;

        public string Description => """
            Ambient rainbow: the palette is spread smoothly across the strip and scrolls very slowly,
            while the overall brightness gently fades in and out so it stays subtle in the background.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            var colors = LEDColor.Colors;
            double position = 0;
            double positionStep = IAnimation.FrameInterval / s_secondsPerColor;
            double breathPhase = 0;
            double breathStep = 2 * Math.PI * IAnimation.FrameInterval / s_secondsPerBreath;
            double ledOffset = s_colorsAcrossStrip * colors.Length / Math.Max(1, driver.NumLeds);

            while (!token.IsCancellationRequested)
            {
                double wave = (1 - Math.Cos(breathPhase)) / 2;
                double brightness = s_minBrightness + (s_maxBrightness - s_minBrightness) * wave;

                for (int i = 0; i < driver.NumLeds; i++)
                {
                    double p = (position + i * ledOffset) % colors.Length;
                    int index = (int)p;
                    double t = p - index;
                    t = t * t * (3 - 2 * t);

                    var from = colors[index];
                    var to = colors[(index + 1) % colors.Length];

                    driver.SetLedColor(i, new LEDColor(
                        (int)((from.Red + (to.Red - from.Red) * t) * brightness),
                        (int)((from.Green + (to.Green - from.Green) * t) * brightness),
                        (int)((from.Blue + (to.Blue - from.Blue) * t) * brightness)));
                }

                driver.Update(sleepSeconds: IAnimation.FrameInterval);
                position = (position + positionStep) % colors.Length;
                breathPhase = (breathPhase + breathStep) % (2 * Math.PI);
            }
        }
    }
}
