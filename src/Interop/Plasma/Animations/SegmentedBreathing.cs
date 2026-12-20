namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class SegmentedBreathing : IAnimation
    {
        // Number of breathing sections across the strip
        private const int s_sectionCount = 4;
        // Width of each section in LEDs
        private const int s_sectionLedWidth = 6;
        // Slow cycle duration for background effect
        private const double s_breatheCycleSeconds = 12.0;
        // Duration to cross-fade to new colors
        private const double s_colorFadeSeconds = 3.0;

        public string Description => """
            Divides the LED strip into evenly spaced sections that breathe together slowly in unison.
            Each section is brightest in the center and tapers toward the edges.
            During the breathing cycle, sections shift smoothly from background Color A to highlight Color B.
            Upon completing a cycle at minimum brightness, the palette seamlessly transitions to new random colors.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            int numLeds = driver.NumLeds;
            double halfSectionWidth = s_sectionLedWidth / 2.0;

            // Pre-calculate center positions of each evenly spaced section
            double[] sectionCenters = CalculateSectionCenters(numLeds, s_sectionCount);

            // Pre-calculate spatial brightness factor for each LED (1.0 at center, 0.0 outside section)
            double[] spatialProfiles = CalculateSpatialProfiles(numLeds, sectionCenters, halfSectionWidth);

            // Select initial colors
            (LEDColor currColorA, LEDColor currColorB) = GetRandomColorPair();
            (LEDColor targetColorA, LEDColor targetColorB) = (currColorA, currColorB);

            double cycleTime = 0.0;
            double colorFadeTime = s_colorFadeSeconds; // Start fully transitioned

            while (!token.IsCancellationRequested)
            {
                // Calculate breathing phase [0.0 .. 1.0] using a raised sine wave (0 at start/end, 1 at peak)
                double breathPhase = (1.0 - Math.Cos(2.0 * Math.PI * (cycleTime / s_breatheCycleSeconds))) / 2.0;

                // Advance color cross-fade timer
                if (colorFadeTime < s_colorFadeSeconds)
                {
                    colorFadeTime += IAnimation.FrameInterval;
                }

                double fadeProgress = Math.Clamp(colorFadeTime / s_colorFadeSeconds, 0.0, 1.0);

                // Blend current colors toward target colors
                LEDColor activeColorA = LEDColor.Lerp(currColorA, targetColorA, fadeProgress);
                LEDColor activeColorB = LEDColor.Lerp(currColorB, targetColorB, fadeProgress);

                // Render each LED along the strip
                for (int i = 0; i < numLeds; i++)
                {
                    double spatialFactor = spatialProfiles[i];

                    // Combined activation = spatial profile * breath cycle strength
                    double intensity = spatialFactor * breathPhase;

                    // Non-section pixels stay Color A; section pixels shift toward Color B based on intensity
                    LEDColor finalColor = LEDColor.Lerp(activeColorA, activeColorB, intensity);

                    driver.SetLedColor(i, finalColor);
                }

                driver.Update(sleepSeconds: IAnimation.FrameInterval);

                // Advance breathing cycle clock
                cycleTime += IAnimation.FrameInterval;

                // When cycle finishes (at lowest brightness)
                if (cycleTime >= s_breatheCycleSeconds)
                {
                    cycleTime = 0.0;

                    // Lock in current colors and select new target palette
                    currColorA = activeColorA;
                    currColorB = activeColorB;
                    (targetColorA, targetColorB) = GetRandomColorPair();
                    colorFadeTime = 0.0; // Reset cross-fade timer
                }
            }
        }

        /// <summary>
        /// Calculates center positions for evenly spaced sections along the strip.
        /// </summary>
        private static double[] CalculateSectionCenters(int totalLeds, int count)
        {
            var centers = new double[count];
            double segmentLength = (double)totalLeds / count;

            for (int k = 0; k < count; k++)
            {
                centers[k] = (k + 0.5) * segmentLength;
            }

            return centers;
        }

        /// <summary>
        /// Pre-computes spatial brightness values for each LED based on distance from the nearest section center.
        /// Uses a raised cosine curve so edges taper smoothly to zero.
        /// </summary>
        private static double[] CalculateSpatialProfiles(int totalLeds, double[] centers, double halfWidth)
        {
            var profiles = new double[totalLeds];

            for (int i = 0; i < totalLeds; i++)
            {
                double minDistance = double.MaxValue;

                foreach (double center in centers)
                {
                    double dist = Math.Abs(i - center);
                    if (dist < minDistance)
                    {
                        minDistance = dist;
                    }
                }

                if (minDistance <= halfWidth)
                {
                    // Raised cosine profile: 1.0 at center, 0.0 at edge
                    double normalizedDist = minDistance / halfWidth;
                    profiles[i] = (1.0 + Math.Cos(Math.PI * normalizedDist)) / 2.0;
                }
                else
                {
                    profiles[i] = 0.0;
                }
            }

            return profiles;
        }

        /// <summary>
        /// Picks two distinct
        /// </summary>
        private static (LEDColor ColorA, LEDColor ColorB) GetRandomColorPair()
        {
            var colorA = LEDColor.Random();
            return (colorA, LEDColor.Random(colorA));
        }
    }
}