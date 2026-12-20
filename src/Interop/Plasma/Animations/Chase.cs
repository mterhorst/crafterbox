namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class Chase : IAnimation
    {
        // Group width relative to the strip length (minimum in LEDs)
        private const double s_groupWidthRatio = 0.12;
        private const double s_minGroupWidth = 3.0;
        // Width of the soft edges relative to the group width (minimum in LEDs)
        private const double s_edgeSoftnessRatio = 0.3;
        private const double s_minEdgeSoftness = 1.0;
        // Seconds to travel from start to end
        private const double s_travelSeconds = 30.0;
        // Brightness of the painted trail relative to the moving group
        private const double s_trailBrightness = 0.4;

        public string Description => """
            A bright group of LEDs, sized relative to the strip length, slowly moves from the first LED to the
            last. Unlike Comet it leaves its color behind: everything it has passed keeps the same color
            at a calmer brightness. When it reaches the end, a new random color is picked and the group starts
            again from the beginning, painting over the old color.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            int numLeds = driver.NumLeds;
            double groupWidth = Math.Max(numLeds * s_groupWidthRatio, s_minGroupWidth);
            double halfWidth = groupWidth / 2.0;
            double feather = Math.Max(groupWidth * s_edgeSoftnessRatio, s_minEdgeSoftness);

            double startPosition = -halfWidth - feather;
            double endPosition = numLeds - 1 + halfWidth + feather;
            double step = (endPosition - startPosition) / s_travelSeconds * IAnimation.FrameInterval;

            double head = startPosition;
            LEDColor previousColor = LEDColor.Random();
            LEDColor color = LEDColor.Random(previousColor);

            while (!token.IsCancellationRequested)
            {
                for (int i = 0; i < numLeds; i++)
                {
                    // Behind the group the new color has been painted, ahead of it the old color remains
                    double painted = SmoothStep((head - i) / feather + 0.5);
                    LEDColor background = LEDColor.Lerp(previousColor, color, painted) * s_trailBrightness;

                    double inGroup = 1.0 - SmoothStep((Math.Abs(i - head) - (halfWidth - feather)) / (2 * feather));

                    driver.SetLedColor(i, LEDColor.Lerp(background, color, inGroup));
                }

                driver.Update(sleepSeconds: IAnimation.FrameInterval);

                head += step;
                if (head >= endPosition)
                {
                    head = startPosition;
                    previousColor = color;
                    color = LEDColor.Random(previousColor);
                }
            }
        }

        private static double SmoothStep(double t)
        {
            t = Math.Clamp(t, 0, 1);
            return t * t * (3 - 2 * t);
        }
    }
}
