namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class NewtonsCradle : IAnimation
    {
        private static readonly Random s_random = Random.Shared;

        private const int s_ballCount = 5;
        // Ball width relative to the strip length (minimum in LEDs)
        private const double s_ballWidthRatio = 0.07;
        private const double s_minBallWidth = 1.5;
        // Share of the slot a ball fills; the rest is the gap between balls
        private const double s_ballFill = 0.8;
        // Width of the soft edge of a ball relative to the ball width (minimum in LEDs)
        private const double s_edgeSoftnessRatio = 0.35;
        private const double s_minEdgeSoftness = 0.75;
        // Maximum swing distance relative to the strip length
        private const double s_swingRange = 0.22;
        // Maximum pendulum angle in radians; larger values linger longer at the extremes
        private const double s_maxAngle = 0.6;
        // Seconds for a ball to swing out and back to the point of impact
        private const double s_swingSeconds = 7.0;
        // Brightness of balls at rest relative to the swinging ball
        private const double s_restBrightness = 0.55;
        // Chance that a strike triggers a new color
        private const double s_colorChangeChance = 0.35;
        // Seconds to cross-fade to the new color
        private const double s_colorFadeSeconds = 3.0;

        private const double s_frameInterval = IAnimation.FrameInterval / 4;

        public string Description => """
            A Newton's cradle: five balls hang in the middle of the strip, the outer ball swings out and back
            like a pendulum, strikes the others, and the ball on the opposite side swings out in turn. The
            balls in the middle stay put. Sizes and distances are relative to the strip length.
            All balls share one color. When a strike lands on the stationary balls, the color may fade
            smoothly into a new random one.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            int numLeds = driver.NumLeds;
            double middle = (numLeds - 1) / 2.0;
            double ballWidth = Math.Max(numLeds * s_ballWidthRatio, s_minBallWidth);
            double halfBody = ballWidth * s_ballFill / 2.0;
            double feather = Math.Max(ballWidth * s_edgeSoftnessRatio, s_minEdgeSoftness);
            double clusterHalf = ballWidth * s_ballCount / 2.0;
            double range = Math.Max(Math.Min(numLeds * s_swingRange, middle - clusterHalf), 0.0);
            double normalizer = Math.Sin(s_maxAngle);

            var restCenters = new double[s_ballCount];
            for (int b = 0; b < s_ballCount; b++)
            {
                restCenters[b] = middle + (b - (s_ballCount - 1) / 2.0) * ballWidth;
            }

            var centers = new double[s_ballCount];
            var brightness = new double[s_ballCount];

            LEDColor currentColor = LEDColor.Random();
            LEDColor targetColor = currentColor;
            double fadeTime = s_colorFadeSeconds;

            double swingTime = 0;
            bool leftSwings = true;

            while (!token.IsCancellationRequested)
            {
                double phase = swingTime / s_swingSeconds;
                double angle = s_maxAngle * Math.Sin(Math.PI * phase);
                double offset = range * Math.Sin(angle) / normalizer;

                int swinger = leftSwings ? 0 : s_ballCount - 1;
                for (int b = 0; b < s_ballCount; b++)
                {
                    centers[b] = restCenters[b];
                    brightness[b] = s_restBrightness;
                }

                centers[swinger] += leftSwings ? -offset : offset;
                // The swinging ball brightens as it leaves the others
                brightness[swinger] = s_restBrightness + (1 - s_restBrightness) * Math.Min(offset / Math.Max(range, 1e-6) * 2, 1);

                if (fadeTime < s_colorFadeSeconds)
                {
                    fadeTime += s_frameInterval;
                }

                double fade = Math.Clamp(fadeTime / s_colorFadeSeconds, 0.0, 1.0);
                fade = fade * fade * (3 - 2 * fade);
                LEDColor color = LEDColor.Lerp(currentColor, targetColor, fade);

                for (int i = 0; i < numLeds; i++)
                {
                    double level = 0;

                    for (int b = 0; b < s_ballCount; b++)
                    {
                        // Soft-edged ball: coverage of this LED's cell by the ball body
                        double distance = Math.Abs(i - centers[b]);
                        double coverage = 1 - Math.Clamp((distance - (halfBody - feather)) / (2 * feather), 0, 1);
                        coverage = coverage * coverage * (3 - 2 * coverage);
                        level = Math.Max(level, coverage * brightness[b]);
                    }

                    driver.SetLedColor(i, new LEDColor(
                        (int)(color.Red * level),
                        (int)(color.Green * level),
                        (int)(color.Blue * level)));
                }

                driver.Update(sleepSeconds: s_frameInterval);

                swingTime += s_frameInterval;
                if (swingTime >= s_swingSeconds)
                {
                    // Strike: the swinging ball lands on the stationary balls and the other side leaves
                    swingTime -= s_swingSeconds;
                    leftSwings = !leftSwings;

                    if (fadeTime >= s_colorFadeSeconds && s_random.NextDouble() < s_colorChangeChance)
                    {
                        currentColor = targetColor;
                        targetColor = LEDColor.Random(currentColor);
                        fadeTime = 0;
                    }
                }
            }
        }
    }
}
