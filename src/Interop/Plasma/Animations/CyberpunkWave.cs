namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class CyberpunkWave : IAnimation
    {
        private const double s_animationSpeed = 0.5;
        private const double s_spatialFrequency = 0.25;

        private static readonly LEDColor s_electricCyan = new(0, 243, 255); // #00F3FF
        private static readonly LEDColor s_neonPink = new(255, 0, 127);    // #FF007F
        private static readonly LEDColor s_deepViolet = new(20, 0, 40);     // #140028

        public string Description => """
            A dynamic Cyberpunk wave pattern flowing across the LEDs, smoothly interpolating
            through a palette of Cyan and Pink with dark violet accents.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            int numLeds = driver.NumLeds;
            double phase = 0.0;

            while (!token.IsCancellationRequested)
            {
                for (int i = 0; i < numLeds; i++)
                {
                    // Primary traveling wave (sine wave normalized to 0.0 - 1.0)
                    double primaryWave = (Math.Sin(i * s_spatialFrequency - phase) + 1.0) / 2.0;

                    // Secondary harmonic wave to add dynamic movement and variation
                    double harmonicPulse = (Math.Sin(i * 0.1 + phase * 0.3) + 1.0) / 2.0;

                    // Combine primary wave with harmonic modulation
                    double blendFactor = Math.Clamp(primaryWave * 0.7 + harmonicPulse * 0.3, 0.0, 1.0);

                    // Interpolate across palette: Deep Violet -> Electric Cyan -> Neon Pink
                    LEDColor ledColor;
                    if (blendFactor < 0.5)
                    {
                        double t = blendFactor * 2.0; // Map 0.0..0.5 to 0.0..1.0
                        ledColor = LEDColor.Lerp(s_deepViolet, s_electricCyan, t);
                    }
                    else
                    {
                        double t = (blendFactor - 0.5) * 2.0; // Map 0.5..1.0 to 0.0..1.0
                        ledColor = LEDColor.Lerp(s_electricCyan, s_neonPink, t);
                    }

                    driver.SetLedColor(i, ledColor);
                }

                driver.Update(sleepSeconds: IAnimation.FrameInterval);

                // Advance wave phase based on speed and frame interval
                phase += s_animationSpeed * IAnimation.FrameInterval;
            }
        }
    }
}