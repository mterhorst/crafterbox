namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class Twinkle : IAnimation
    {
        private static readonly Random s_random = Random.Shared;
        // Chance per frame that a new star appears
        private const double s_spawnChancePerFrame = 0.08;
        // Maximum number of simultaneous stars, as a share of the strip length (minimum count applies)
        private const double s_maxStarsRatio = 0.12;
        private const int s_minMaxStars = 3;
        // Glow radius relative to the strip length (minimum in LEDs); each star varies around this
        private const double s_radiusRatio = 0.03;
        private const double s_minRadius = 1.5;
        private const double s_minRadiusScale = 0.7;
        private const double s_maxRadiusScale = 1.3;
        // Seconds a star lives from first glow to fully dark
        private const double s_minLifetime = 5.0;
        private const double s_maxLifetime = 9.0;
        // Share of the lifetime used to swell in; the rest is a slow fade out
        private const double s_riseShare = 0.3;

        private readonly record struct Star(double Position, double Radius, double Age, double Lifetime, LEDColor Color);

        public string Description => """
            Soft stars occasionally appear at random places in a random palette color. Each star is a
            small glow that spreads over several LEDs, swells in smoothly, and then slowly fades back to
            dark, giving a gentle, sparse twinkling effect. Overlapping stars blend additively.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            int numLeds = driver.NumLeds;
            int maxStars = Math.Max(s_minMaxStars, (int)(numLeds * s_maxStarsRatio));
            double baseRadius = Math.Max(numLeds * s_radiusRatio, s_minRadius);
            var stars = new List<Star>();
            var red = new double[numLeds];
            var green = new double[numLeds];
            var blue = new double[numLeds];

            while (!token.IsCancellationRequested)
            {
                if (stars.Count < maxStars && s_random.NextDouble() < s_spawnChancePerFrame)
                {
                    stars.Add(new Star
                    (
                        Position: s_random.NextDouble() * (numLeds - 1),
                        Radius: baseRadius * (s_minRadiusScale + s_random.NextDouble() * (s_maxRadiusScale - s_minRadiusScale)),
                        Age: 0,
                        Lifetime: s_minLifetime + s_random.NextDouble() * (s_maxLifetime - s_minLifetime),
                        Color: LEDColor.Random()
                    ));
                }

                Array.Clear(red);
                Array.Clear(green);
                Array.Clear(blue);

                for (int s = 0; s < stars.Count; s++)
                {
                    var star = stars[s];
                    double level = Envelope(star.Age / star.Lifetime);

                    for (int i = 0; i < numLeds; i++)
                    {
                        double d = (i - star.Position) / star.Radius;
                        double falloff = Math.Exp(-d * d) * level;

                        red[i] += star.Color.Red * falloff;
                        green[i] += star.Color.Green * falloff;
                        blue[i] += star.Color.Blue * falloff;
                    }

                    stars[s] = star with { Age = star.Age + IAnimation.FrameInterval };
                }

                stars.RemoveAll(x => x.Age >= x.Lifetime);

                for (int i = 0; i < numLeds; i++)
                {
                    driver.SetLedColor(i, new LEDColor(
                        (int)Math.Min(255, red[i]),
                        (int)Math.Min(255, green[i]),
                        (int)Math.Min(255, blue[i])));
                }

                driver.Update(sleepSeconds: IAnimation.FrameInterval);
            }
        }

        /// <summary>
        /// Brightness over a star's life: a smooth swell in, then a slower smooth fade out.
        /// </summary>
        private static double Envelope(double progress)
        {
            double t = progress < s_riseShare
                ? progress / s_riseShare
                : 1 - (progress - s_riseShare) / (1 - s_riseShare);

            t = Math.Clamp(t, 0, 1);
            return t * t * (3 - 2 * t);
        }
    }
}
