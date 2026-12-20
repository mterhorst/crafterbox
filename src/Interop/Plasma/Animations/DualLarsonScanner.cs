namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class DualLarsonScanner : IAnimation
    {
        private const double s_ledsPerSecond = 4.0;
        private const int s_groupLedCount = 4;
        private const double s_edgeBrightness = 0.4;
        private static readonly double s_fadeDistanceLeds = 3.0;

        public string Description => """
            Two groups of LEDs start at opposite ends of the strip and travel towards each other.
            Each group has its own random color movement.
            Once both groups reach the opposite end, the cycle restarts with two new, different random colors.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            int numLeds = driver.NumLeds;
            int groupSize = Math.Clamp(s_groupLedCount, 1, numLeds);
            double travel = numLeds - groupSize;
            double step = s_ledsPerSecond * IAnimation.FrameInterval;
            double offset = 0;

            var (colorA, colorB) = PickColors();
            var buffer = new double[numLeds * 3];

            while (!token.IsCancellationRequested)
            {
                Array.Clear(buffer);

                double envelope = GetEnvelope(offset, travel);

                AddGroup(buffer, offset, groupSize, colorA, envelope);
                AddGroup(buffer, travel - offset, groupSize, colorB, envelope);

                for (int i = 0; i < numLeds; i++)
                {
                    driver.SetLedColor(i, new LEDColor(
                        (int)Math.Min(buffer[i * 3], 255),
                        (int)Math.Min(buffer[i * 3 + 1], 255),
                        (int)Math.Min(buffer[i * 3 + 2], 255)));
                }

                driver.Update(sleepSeconds: IAnimation.FrameInterval);

                offset += step;
                if (offset > travel)
                {
                    offset = 0;
                    (colorA, colorB) = PickColors();
                }
            }
        }

        private static double GetEnvelope(double offset, double travel)
        {
            if (s_fadeDistanceLeds <= 0)
            {
                return 1.0;
            }

            double fadeIn = offset / s_fadeDistanceLeds;
            double fadeOut = (travel - offset) / s_fadeDistanceLeds;
            double t = Math.Clamp(Math.Min(fadeIn, fadeOut), 0, 1);

            return t * t * (3 - 2 * t);
        }

        private static void AddGroup(double[] buffer, double start, int groupSize, LEDColor color, double envelope)
        {
            for (int k = 0; k < groupSize; k++)
            {
                bool isEdge = groupSize > 2 && (k == 0 || k == groupSize - 1);
                double brightness = (isEdge ? s_edgeBrightness : 1.0) * envelope;

                double position = start + k;
                int lower = (int)Math.Floor(position);
                double fraction = position - lower;

                AddLed(buffer, lower, color, brightness * (1 - fraction));
                AddLed(buffer, lower + 1, color, brightness * fraction);
            }
        }

        private static void AddLed(double[] buffer, int index, LEDColor color, double brightness)
        {
            if (index < 0 || index * 3 >= buffer.Length || brightness <= 0)
            {
                return;
            }

            buffer[index * 3] += color.Red * brightness;
            buffer[index * 3 + 1] += color.Green * brightness;
            buffer[index * 3 + 2] += color.Blue * brightness;
        }

        private static (LEDColor, LEDColor) PickColors()
        {
            var a = LEDColor.Random();
            return (a, LEDColor.Random(a));
        }
    }
}
