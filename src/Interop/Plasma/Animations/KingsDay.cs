namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class KingsDay : IAnimation
    {
        private static readonly Random s_random = Random.Shared;

        private static readonly LEDColor s_orangeDeep = new(255, 95, 0);
        private static readonly LEDColor s_orangeLight = new(255, 135, 10);
        private static readonly LEDColor[] s_flagColors =
        [
            new(230, 0, 20),     // Red
            new(240, 240, 230),  // White
            new(0, 40, 255),     // Blue
        ];

        // Patch half width relative to the strip length (minimum in LEDs)
        private const double s_patchWidthRatio = 0.05;
        private const double s_minPatchWidth = 1.5;
        // Minimum distance between patch centers relative to the strip length
        private const double s_minSeparationRatio = 0.2;
        // Seconds a patch stays in place before moving (random between min and max)
        private const double s_stayMinSeconds = 45.0;
        private const double s_stayMaxSeconds = 90.0;
        // Seconds a patch takes to fade out at the old place, and again to fade in at the new one
        private const double s_fadeSeconds = 6.0;
        // Seconds for a slow orange shimmer to travel along the strip
        private const double s_shimmerSeconds = 18.0;
        private const double s_shimmerLedOffset = 0.2;

        private const double s_frameInterval = IAnimation.FrameInterval / 2;

        private sealed class Patch(LEDColor color)
        {
            public LEDColor Color { get; } = color;
            public double Center { get; set; }
            public double Weight { get; set; } = 1;
            public int Direction { get; set; }
            public double NextMove { get; set; }
        }

        public string Description => """
            King's Day (27 April), the Dutch national holiday: the strip glows orange, the color of the
            House of Orange, with one soft patch each of red, white and blue, the colors of the Dutch flag.
            The patches sit at random places, never next to each other, in any order. After a long time
            each patch fades out and fades in again at a new place.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            int numLeds = driver.NumLeds;
            double width = Math.Max(numLeds * s_patchWidthRatio, s_minPatchWidth);
            double minSeparation = Math.Max(numLeds * s_minSeparationRatio, width * 5);
            double fadeStep = s_frameInterval / s_fadeSeconds;
            double time = 0;

            var patches = CreatePatches(numLeds);
            foreach (var patch in patches)
            {
                patch.NextMove = time + NextStayInterval();
            }

            while (!token.IsCancellationRequested)
            {
                foreach (var patch in patches)
                {
                    UpdatePatch(patch, patches, time, fadeStep, numLeds, minSeparation);
                }

                for (int i = 0; i < numLeds; i++)
                {
                    double wave = (Math.Sin(2 * Math.PI * time / s_shimmerSeconds + i * s_shimmerLedOffset) + 1) / 2;
                    LEDColor color = LEDColor.Lerp(s_orangeDeep, s_orangeLight, wave);

                    foreach (var patch in patches)
                    {
                        double d = (i - patch.Center) / width;
                        double coverage = Math.Exp(-d * d);
                        double weight = patch.Weight * patch.Weight * (3 - 2 * patch.Weight);
                        color = LEDColor.Lerp(color, patch.Color, coverage * weight);
                    }

                    driver.SetLedColor(i, color);
                }

                driver.Update(sleepSeconds: s_frameInterval);
                time += s_frameInterval;
            }
        }

        private static void UpdatePatch(Patch patch, Patch[] patches, double time, double fadeStep, int numLeds, double minSeparation)
        {
            if (patch.Direction == 0 && time >= patch.NextMove)
            {
                patch.Direction = -1;
            }

            if (patch.Direction == 0)
            {
                return;
            }

            patch.Weight += patch.Direction * fadeStep;

            if (patch.Weight <= 0)
            {
                patch.Weight = 0;
                patch.Direction = 1;
                patch.Center = PickCenter(patch, patches, numLeds, minSeparation);
            }
            else if (patch.Weight >= 1)
            {
                patch.Weight = 1;
                patch.Direction = 0;
                patch.NextMove = time + NextStayInterval();
            }
        }

        private static Patch[] CreatePatches(int numLeds)
        {
            // Shuffle the flag colors so they appear in any order, one per third of the strip
            var colors = s_flagColors.ToArray();
            s_random.Shuffle(colors);

            var patches = new Patch[colors.Length];
            double slot = (double)numLeds / colors.Length;

            for (int k = 0; k < colors.Length; k++)
            {
                patches[k] = new Patch(colors[k])
                {
                    Center = (k + 0.5) * slot + (s_random.NextDouble() - 0.5) * slot * 0.5
                };
            }

            return patches;
        }

        private static double PickCenter(Patch patch, Patch[] patches, int numLeds, double minSeparation)
        {
            for (int attempt = 0; attempt < 100; attempt++)
            {
                double candidate = s_random.NextDouble() * (numLeds - 1);
                bool separated = true;

                foreach (var other in patches)
                {
                    if (!ReferenceEquals(other, patch) && Math.Abs(other.Center - candidate) < minSeparation)
                    {
                        separated = false;
                        break;
                    }
                }

                if (separated)
                {
                    return candidate;
                }
            }

            return patch.Center;
        }

        private static double NextStayInterval() =>
            s_stayMinSeconds + s_random.NextDouble() * (s_stayMaxSeconds - s_stayMinSeconds);
    }
}
