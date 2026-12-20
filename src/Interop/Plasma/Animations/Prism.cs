namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class Prism : IAnimation
    {
        // Seconds for the sun to sweep from one side to the other and back
        private const double s_sweepSeconds = 60.0;
        // Beam travel range relative to the strip length
        private const double s_sweepRange = 0.35;
        // Beam width relative to the strip length (minimum in LEDs for short strips)
        private const double s_beamWidthRatio = 0.08;
        private const double s_minBeamWidth = 2.0;
        // Prism size relative to the strip length (minimum half width in LEDs)
        private const double s_prismWidthRatio = 0.14;
        private const double s_minPrismHalfWidth = 2.0;
        // Color separation (in beam widths) far from, and at, the prism
        private const double s_baseDispersion = 0.35;
        private const double s_prismDispersion = 1.6;
        // Sweep position (-1..1) around the middle over which the dispersion direction reverses
        private const double s_sideBlendRange = 0.3;
        // Strength of the beam and of the prism body glow
        private const double s_beamStrength = 0.9;
        private const double s_bodyStrength = 0.12;

        private static readonly LEDColor s_prismBody = new(120, 170, 255);

        public string Description => """
            Sunlight slowly sweeping across a glass prism that sits still in the middle of the strip.
            The prism itself glows faintly pale blue. The light that hits it is split into its red, green
            and blue parts, which are displaced from each other (chromatic aberration), so the white beam
            fringes into red on one side and blue on the other, and fans out the closer it gets to the prism.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            int numLeds = driver.NumLeds;
            double middle = (numLeds - 1) / 2.0;
            double beamWidth = Math.Max(numLeds * s_beamWidthRatio, s_minBeamWidth);
            double prismHalf = Math.Max(numLeds * s_prismWidthRatio / 2.0, s_minPrismHalfWidth);
            double time = 0;

            while (!token.IsCancellationRequested)
            {
                double sweep = Math.Sin(2.0 * Math.PI * time / s_sweepSeconds);
                double beamCenter = middle + sweep * numLeds * s_sweepRange;

                // The closer the beam is to the prism, the stronger the dispersion
                double closeness = 1.0 - Math.Clamp(Math.Abs(beamCenter - middle) / (prismHalf * 3.0), 0.0, 1.0);
                closeness = closeness * closeness * (3 - 2 * closeness);
                double dispersion = (s_baseDispersion + (s_prismDispersion - s_baseDispersion) * closeness) * beamWidth;

                // Red shifts away from the sun's side, blue toward it. The direction fades through zero
                // while the beam crosses the middle, so the colors merge and separate again instead of swapping.
                double side = Math.Clamp(sweep / s_sideBlendRange, -1.0, 1.0);
                side = Math.Sign(side) * SmoothStep(0.0, 1.0, Math.Abs(side));

                // Slow shimmer of the glass
                double shimmer = 1.0 + 0.15 * Math.Sin(time * 0.5);

                for (int i = 0; i < numLeds; i++)
                {
                    double red = Beam(i, beamCenter + side * dispersion, beamWidth * 1.1);
                    double green = Beam(i, beamCenter, beamWidth);
                    double blue = Beam(i, beamCenter - side * dispersion, beamWidth * 0.9);

                    double prismMask = 1.0 - SmoothStep(prismHalf * 0.6, prismHalf, Math.Abs(i - middle));
                    double body = prismMask * s_bodyStrength * shimmer;

                    driver.SetLedColor(i, new LEDColor(
                        ToByte(255 * (red * s_beamStrength) + s_prismBody.Red * body),
                        ToByte(255 * (green * s_beamStrength) + s_prismBody.Green * body),
                        ToByte(255 * (blue * s_beamStrength) + s_prismBody.Blue * body)));
                }

                driver.Update(sleepSeconds: IAnimation.FrameInterval);
                time += IAnimation.FrameInterval;
            }
        }

        private static double Beam(int index, double center, double width)
        {
            double d = (index - center) / width;
            return Math.Exp(-d * d);
        }

        private static double SmoothStep(double edge0, double edge1, double value)
        {
            double t = Math.Clamp((value - edge0) / (edge1 - edge0), 0, 1);
            return t * t * (3 - 2 * t);
        }

        private static int ToByte(double value) => (int)Math.Clamp(value, 0, 255);
    }
}
