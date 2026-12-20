namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class BigPulse : IAnimation
    {
        private const double s_expandSeconds = 4.0;
        private const double s_collapseSeconds = 5.0;
        private const double s_holdSeconds = 0.3;
        private const double s_restSeconds = 0.6;

        // Brightness of the outermost LED relative to the center LED (0..1).
        private const double s_edgeBrightness = 0.25;

        // Brightness of the pulse at its smallest size relative to its full size (0..1).
        private const double s_minGain = 0.1;

        private const double s_frameInterval = IAnimation.FrameInterval / 4;

        public string Description => """
            A pulse that starts with the brightest LED(s) in the middle and expands outwards on both sides.
            LEDs are smoothly faded in with the same random color; every newly lit LED is dimmer than the
            ones before it, while the already lit LEDs get slightly brighter with each step.
            Once the lowest and highest index are reached the process reverses and fades out towards the
            middle. The next cycle then starts with a new random color.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            int numLeds = driver.NumLeds;
            double center = (numLeds - 1) / 2.0;
            double half = Math.Max(center, 1.0);

            double cycleSeconds = s_expandSeconds + s_holdSeconds + s_collapseSeconds + s_restSeconds;
            double time = 0;
            var color = LEDColor.Random();

            while (!token.IsCancellationRequested)
            {
                double progress = GetProgress(time);
                double radius = -1 + (half + 1) * progress;
                double gain = s_minGain + (1 - s_minGain) * progress;

                for (int i = 0; i < numLeds; i++)
                {
                    double distance = Math.Abs(i - center);
                    double coverage = Math.Clamp(radius - distance + 1, 0, 1);
                    coverage = coverage * coverage * (3 - 2 * coverage);

                    double falloff = 1 - (1 - s_edgeBrightness) * Math.Min(distance / half, 1);
                    double brightness = coverage * falloff * gain;

                    driver.SetLedColor(i, new LEDColor(
                        (int)(color.Red * brightness),
                        (int)(color.Green * brightness),
                        (int)(color.Blue * brightness)));
                }

                driver.Update(sleepSeconds: s_frameInterval);

                time += s_frameInterval;
                if (time >= cycleSeconds)
                {
                    time -= cycleSeconds;
                    color = LEDColor.Random(color);
                }
            }
        }

        /// <summary>
        /// Returns how far the pulse has expanded (0 = dark, 1 = fully expanded) at the given cycle time.
        /// </summary>
        private static double GetProgress(double time)
        {
            if (time < s_expandSeconds)
            {
                return Smooth(time / s_expandSeconds);
            }

            time -= s_expandSeconds;
            if (time < s_holdSeconds)
            {
                return 1;
            }

            time -= s_holdSeconds;
            if (time < s_collapseSeconds)
            {
                return 1 - Smooth(time / s_collapseSeconds);
            }

            return 0;
        }

        private static double Smooth(double t)
        {
            t = Math.Clamp(t, 0, 1);
            return t * t * (3 - 2 * t);
        }
    }
}
