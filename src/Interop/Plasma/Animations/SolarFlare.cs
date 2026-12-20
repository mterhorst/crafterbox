namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class SolarFlare : IAnimation
    {
        private const double s_animationSpeed = 0.4;
        private const double s_spatialScale = 0.07;

        // Solar / Pure Gold Palette
        private static readonly LEDColor s_deepAmber = new(184, 92, 0);         // #B85C00 - Deep solar troughs
        private static readonly LEDColor s_pureGold = new(255, 215, 0);         // #FFD700 - Rich surface gold
        private static readonly LEDColor s_brightYellowWhite = new(255, 248, 220); // #FFF8DC - Solar flare core

        public string Description => """
            Simulates the chaotic, roiling surface of a star with turbulent solar flares.
            Uses multi-octave harmonic waves combined with a Pure Gold and solar plasma palette.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            int numLeds = driver.NumLeds;
            double time = 0.0;

            while (!token.IsCancellationRequested)
            {
                for (int i = 0; i < numLeds; i++)
                {
                    double x = i * s_spatialScale;

                    // Generate multi-frequency harmonic turbulence for organic plasma movement
                    double noise1 = Math.Sin(x - time * 1.5) * 0.5 + 0.5;
                    double noise2 = Math.Sin(x * 2.1 + time * 2.3) * 0.25 + 0.25;
                    double noise3 = Math.Sin(x * 3.1 - time * 2.7) * 0.0625 + 0.0625;

                    double combinedNoise = Math.Clamp(noise1 + noise2 + noise3, 0.0, 1.0);

                    // Add high-intensity solar flare flashes sweeping across the strip
                    double flare = Math.Pow(Math.Max(0.0, Math.Sin(x * 0.5 + time * 2.5)), 2.0) * 0.2;
                    double intensity = Math.Clamp(combinedNoise + flare, 0.0, 1.0);

                    // Interpolate across palette: Deep Amber -> Pure Gold -> Bright Yellow-White
                    LEDColor color;
                    if (intensity < 0.5)
                    {
                        double t = intensity * 2.0; // Map 0.0..0.5 to 0.0..1.0
                        color = LEDColor.Lerp(s_deepAmber, s_pureGold, t);
                    }
                    else
                    {
                        double t = (intensity - 0.5) * 2.0; // Map 0.5..1.0 to 0.0..1.0
                        color = LEDColor.Lerp(s_pureGold, s_brightYellowWhite, t);
                    }

                    driver.SetLedColor(i, color);
                }

                driver.Update(sleepSeconds: IAnimation.FrameInterval);

                // Advance simulation time
                time += s_animationSpeed * IAnimation.FrameInterval;
            }
        }
    }
}