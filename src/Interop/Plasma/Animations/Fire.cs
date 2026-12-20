namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class Fire : IAnimation
    {
        private static readonly Random s_random = Random.Shared;

        // Slows the simulation so the flames move calmly instead of flickering
        private const double s_frameIntervalScale = 1.0;
        // Max heat lost per LED per frame, scaled by strip length
        private const double s_cooling = 0.6;
        // Chance per frame that a new spark ignites near the base
        private const double s_sparkChance = 0.35;
        // How quickly the displayed heat follows the simulated heat (0-1, lower is smoother)
        private const double s_smoothing = 0.35;

        public string Description => """
            Simulates a flickering fire: heat is generated at the first LED, drifts along the strip
            while cooling at random, and is shown as a palette from deep red through orange to yellow.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            int count = driver.NumLeds;
            var heat = new double[count];
            var shown = new double[count];

            while (!token.IsCancellationRequested)
            {
                // Cool every cell down a little at random
                double maxCool = s_cooling * 2.0 / count + 0.02;
                for (int i = 0; i < count; i++)
                {
                    heat[i] = Math.Max(0.0, heat[i] - s_random.NextDouble() * maxCool);
                }

                // Heat drifts away from the base, diffusing as it goes
                for (int i = count - 1; i >= 2; i--)
                {
                    heat[i] = (heat[i - 1] + heat[i - 2] + heat[i - 2]) / 3.0;
                }

                // The base keeps burning, with occasional bigger flare-ups
                heat[0] = Math.Max(heat[0], 0.6 + s_random.NextDouble() * 0.4);

                if (s_random.NextDouble() < s_sparkChance)
                {
                    int pos = s_random.Next(Math.Min(count, 7));
                    heat[pos] = Math.Min(1.0, heat[pos] + 0.4 + s_random.NextDouble() * 0.4);
                }

                for (int i = 0; i < count; i++)
                {
                    shown[i] += (heat[i] - shown[i]) * s_smoothing;
                    driver.SetLedColor(i, HeatColor(shown[i]));
                }

                driver.Update(sleepSeconds: IAnimation.FrameInterval * s_frameIntervalScale);
            }
        }

        // Black -> deep red -> orange -> yellow
        private static LEDColor HeatColor(double heat)
        {
            heat = Math.Clamp(heat, 0.0, 1.0);
            double scaled = heat * 3.0;

            if (scaled < 1.0)
            {
                return new LEDColor((int)(scaled * 200), 0, 0);
            }

            if (scaled < 2.0)
            {
                return new LEDColor(200 + (int)((scaled - 1.0) * 55), (int)((scaled - 1.0) * 100), 0);
            }

            return new LEDColor(255, 100 + (int)((scaled - 2.0) * 120), (int)((scaled - 2.0) * 25));
        }
    }
}
