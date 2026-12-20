namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class Confetti : IAnimation
    {
        private static readonly Random s_random = Random.Shared;
        private const double s_spawnChancePerFrame = 0.6;
        private const double s_fadeFactorPerFrame = 0.96;
        private const double s_fadeInSeconds = 0.6;

        public string Description => """
            Random LEDs are lit with random palette colors while every LED continuously fades out,
            leaving a scattering of overlapping colored speckles that linger briefly.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            int numLeds = driver.NumLeds;
            var red = new double[numLeds];
            var green = new double[numLeds];
            var blue = new double[numLeds];
            var level = new double[numLeds];
            var rising = new bool[numLeds];
            double fadeInStep = IAnimation.FrameInterval / s_fadeInSeconds;

            while (!token.IsCancellationRequested)
            {
                if (s_random.NextDouble() < s_spawnChancePerFrame)
                {
                    int index = s_random.Next(numLeds);
                    var color = LEDColor.Random();
                    red[index] = color.Red;
                    green[index] = color.Green;
                    blue[index] = color.Blue;
                    rising[index] = true;
                }

                for (int i = 0; i < numLeds; i++)
                {
                    if (rising[i])
                    {
                        level[i] += fadeInStep;
                        if (level[i] >= 1)
                        {
                            level[i] = 1;
                            rising[i] = false;
                        }
                    }
                    else
                    {
                        level[i] *= s_fadeFactorPerFrame;
                    }

                    driver.SetLedColor(i, new LEDColor((int)(red[i] * level[i]), (int)(green[i] * level[i]), (int)(blue[i] * level[i])));
                }

                driver.Update(sleepSeconds: IAnimation.FrameInterval);
            }
        }
    }
}
