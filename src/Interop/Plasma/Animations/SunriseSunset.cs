namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class SunriseSunset : IAnimation
    {
        // Duration of a full night -> day -> night cycle
        private const double s_cycleSeconds = 240.0;
        // How far the horizon front spreads along the strip (0 = whole strip changes together)
        private const double s_spread = 0.6;

        // Gradient from night to day: position (0..1) and color
        private static readonly (double Position, LEDColor Color)[] s_stops =
        [
            (0.00, new(10,   0,  40)),   // Deep indigo
            (0.30, new(110,  0, 110)),   // Magenta
            (0.60, new(255, 70,  10)),   // Orange
            (1.00, new(255, 200, 110)),  // Warm pale gold
        ];

        public string Description => """
            A very slow day cycle: deep indigo turns to magenta, orange and finally a warm pale gold,
            then reverses into dusk. The change spreads from the first LED like a horizon, so the
            color varies across the strip as well as over time.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            int numLeds = driver.NumLeds;
            double time = 0;

            while (!token.IsCancellationRequested)
            {
                // 0 = night, 1 = full day, eased with a raised cosine
                double day = (1.0 - Math.Cos(2.0 * Math.PI * time / s_cycleSeconds)) / 2.0;

                for (int i = 0; i < numLeds; i++)
                {
                    double u = numLeds > 1 ? (double)i / (numLeds - 1) : 0.0;
                    double value = Math.Clamp(day * (1.0 + s_spread) - u * s_spread, 0.0, 1.0);
                    driver.SetLedColor(i, Sample(value));
                }

                driver.Update(sleepSeconds: IAnimation.FrameInterval);

                time += IAnimation.FrameInterval;
                if (time >= s_cycleSeconds)
                {
                    time -= s_cycleSeconds;
                }
            }
        }

        private static LEDColor Sample(double position)
        {
            for (int i = 1; i < s_stops.Length; i++)
            {
                var (upperPosition, upperColor) = s_stops[i];
                if (position <= upperPosition)
                {
                    var (lowerPosition, lowerColor) = s_stops[i - 1];
                    return LEDColor.Lerp(lowerColor, upperColor, (position - lowerPosition) / (upperPosition - lowerPosition));
                }
            }

            return s_stops[^1].Color;
        }
    }
}
