namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class Halloween : IAnimation
    {
        private static readonly Random s_random = Random.Shared;
        private static readonly LEDColor s_orange = new(255, 90, 0);
        private static readonly LEDColor s_purple = new(130, 0, 200);
        private static readonly LEDColor s_green = new(60, 255, 0);

        private const double s_colorShiftSeconds = 20.0;
        private const double s_ledPhaseOffset = 0.35;
        private const double s_minBrightness = 0.25;
        private const double s_flickerRetargetChance = 0.15;
        private const double s_flickerSmoothing = 0.2;
        private const double s_ghostChancePerFrame = 0.03;
        private const double s_ghostFadePerFrame = 0.96;

        public string Description => """
            Halloween theme: the LEDs flicker like candlelight while slowly shifting between orange and
            purple, with an occasional green glow that appears on a random LED and fades away.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            var numLeds = driver.NumLeds;
            var flicker = new double[numLeds];
            var flickerTarget = new double[numLeds];
            var ghost = new double[numLeds];
            double time = 0;

            Array.Fill(flicker, 0.6);
            Array.Fill(flickerTarget, 0.6);

            while (!token.IsCancellationRequested)
            {
                if (s_random.NextDouble() < s_ghostChancePerFrame)
                {
                    ghost[s_random.Next(numLeds)] = 1.0;
                }

                for (int i = 0; i < numLeds; i++)
                {
                    if (s_random.NextDouble() < s_flickerRetargetChance)
                    {
                        flickerTarget[i] = s_minBrightness + s_random.NextDouble() * (1 - s_minBrightness);
                    }

                    flicker[i] += (flickerTarget[i] - flicker[i]) * s_flickerSmoothing;

                    double wave = Math.Sin(2 * Math.PI * time / s_colorShiftSeconds + i * s_ledPhaseOffset);
                    double mix = (wave + 1) / 2;

                    var color = LEDColor.Lerp(LEDColor.Lerp(s_orange, s_purple, mix), s_green, ghost[i]);

                    ghost[i] *= s_ghostFadePerFrame;

                    driver.SetLedColor(i, color * flicker[i]);
                }

                driver.Update(sleepSeconds: IAnimation.FrameInterval);
                time += IAnimation.FrameInterval;
            }
        }
    }
}
