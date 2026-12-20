namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class OceanShimmer : IAnimation
    {
        private const double s_animationSpeed = 0.4;
        private const double s_spatialScale = 0.07;

        private static readonly LEDColor s_abyssalBlue = new(0, 15, 45);
        private static readonly LEDColor s_oceanTeal = new(0, 119, 182);
        private static readonly LEDColor s_shimmerCyan = new(144, 224, 239);

        public string Description => """
            Sunlight shimmering through water: overlapping sine waves create sharp, sparkling refractions
            of pale cyan light rippling over a deep ocean teal background, like sunlight on the sea floor.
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

                    double wave1 = Math.Sin(x - time * 1.8) * 0.5 + 0.5;
                    double wave2 = Math.Sin(x * 1.6 + time * 1.3) * 0.5 + 0.5;
                    double wave3 = Math.Sin(x * 0.7 - time * 0.9) * 0.5 + 0.5;

                    double combined = (wave1 * wave2) + (wave3 * 0.3);
                    double intensity = Math.Clamp(Math.Pow(combined, 1.1), 0.0, 1.0);

                    LEDColor color;
                    if (intensity < 0.5)
                    {
                        color = LEDColor.Lerp(s_abyssalBlue, s_oceanTeal, intensity * 2.0);
                    }
                    else
                    {
                        color = LEDColor.Lerp(s_oceanTeal, s_shimmerCyan, (intensity - 0.5) * 2.0);
                    }

                    driver.SetLedColor(i, color);
                }

                driver.Update(sleepSeconds: IAnimation.FrameInterval);

                time += s_animationSpeed * IAnimation.FrameInterval;
            }
        }
    }
}
