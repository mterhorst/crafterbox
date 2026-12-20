namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class MeteorRain : IAnimation
    {
        private static readonly Random s_random = Random.Shared;
        private const double s_spawnChancePerFrame = 0.03;
        private const double s_minLedsPerSecond = 1.0;
        private const double s_maxLedsPerSecond = 3.0;
        private const double s_minSize = 0.6;
        private const double s_maxSize = 1.6;
        private const double s_baseTrailLength = 5.0;
        private const double s_baseFadeInLength = 4.0;
        private const int s_maxDrops = 5;

        /// <param name="Direction">+1 travels toward the highest index, -1 toward index 0.</param>
        /// <param name="Size">Scales the trail and fade-in lengths.</param>
        public record struct Drop(double Position, double Speed, int Direction, double Size, LEDColor Color);

        public string Description => """
            Several soft drops travel across the LEDs at once, each with its own size, speed and color,
            leaving a fading trail. New drops spawn at random at either end of the strip and travel
            all the way to the opposite end.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            int numLeds = driver.NumLeds;
            var drops = new List<Drop>();
            var red = new double[numLeds];
            var green = new double[numLeds];
            var blue = new double[numLeds];

            while (!token.IsCancellationRequested)
            {
                if (drops.Count < s_maxDrops && s_random.NextDouble() < s_spawnChancePerFrame)
                {
                    double size = s_minSize + s_random.NextDouble() * (s_maxSize - s_minSize);
                    int direction = s_random.Next(2) == 0 ? 1 : -1;
                    double fadeIn = s_baseFadeInLength * size;

                    drops.Add(new Drop
                    (
                        Position: direction < 0 ? numLeds - 1 + fadeIn : -fadeIn,
                        Speed: s_minLedsPerSecond + s_random.NextDouble() * (s_maxLedsPerSecond - s_minLedsPerSecond),
                        Direction: direction,
                        Size: size,
                        Color: LEDColor.Random()
                    ));
                }

                Array.Clear(red);
                Array.Clear(green);
                Array.Clear(blue);

                for (int i = 0; i < drops.Count; i++)
                {
                    var drop = drops[i];
                    double trailLength = s_baseTrailLength * drop.Size;
                    double fadeInLength = s_baseFadeInLength * drop.Size;

                    for (int y = 0; y < numLeds; y++)
                    {
                        // Positive distance is behind the head (the trail), negative is ahead of it.
                        double distance = (y - drop.Position) * -drop.Direction;
                        if (distance < -fadeInLength || distance > trailLength)
                            continue;

                        double t = 1 + distance / fadeInLength;
                        double brightness = distance < 0
                            ? t * t * (3 - 2 * t)
                            : Math.Pow(1 - distance / trailLength, 2);

                        red[y] = Math.Max(red[y], drop.Color.Red * brightness);
                        green[y] = Math.Max(green[y], drop.Color.Green * brightness);
                        blue[y] = Math.Max(blue[y], drop.Color.Blue * brightness);
                    }

                    drops[i] = drop with
                    {
                        Position = drop.Position + drop.Direction * drop.Speed * IAnimation.FrameInterval
                    };
                }

                drops.RemoveAll(d => d.Direction < 0
                    ? d.Position < -s_baseTrailLength * d.Size
                    : d.Position > numLeds - 1 + s_baseTrailLength * d.Size);

                for (int i = 0; i < numLeds; i++)
                    driver.SetLedColor(i, new LEDColor((int)red[i], (int)green[i], (int)blue[i]));

                driver.Update(sleepSeconds: IAnimation.FrameInterval);
            }
        }
    }
}
