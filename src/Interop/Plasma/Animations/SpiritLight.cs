namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class SpiritLight : IAnimation
    {
        private static readonly Random s_random = Random.Shared;
        private static readonly LEDColor s_forestGlow = new(0, 60, 70);
        private static readonly LEDColor s_spirit = new(150, 255, 255);
        private static readonly LEDColor s_gold = new(255, 170, 20);

        private const double s_glowBreathSeconds = 14.0;
        private const double s_glowLedPhaseOffset = 0.25;
        private const double s_spawnChancePerFrame = 0.02;
        private const double s_goldChance = 0.15;
        private const int s_maxOrbs = 5;
        private const double s_orbRadius = 4.0;
        private const double s_minOrbSpeed = 0.5;
        private const double s_maxOrbSpeed = 2.0;
        private const double s_minOrbLifetime = 8.0;
        private const double s_maxOrbLifetime = 16.0;

        private readonly record struct Orb(double Position, double Velocity, double Age, double Lifetime, LEDColor Color);

        public string Description => """
            Inspired by Ori and the Blind Forest: a dim, softly breathing teal glow with gentle orbs of
            pale spirit light that drift across the LEDs, swell, and fade away. Orbs are occasionally golden.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            var numLeds = driver.NumLeds;
            var orbs = new List<Orb>();
            var red = new double[numLeds];
            var green = new double[numLeds];
            var blue = new double[numLeds];
            double time = 0;

            while (!token.IsCancellationRequested)
            {
                if (orbs.Count < s_maxOrbs && s_random.NextDouble() < s_spawnChancePerFrame)
                {
                    double speed = s_minOrbSpeed + s_random.NextDouble() * (s_maxOrbSpeed - s_minOrbSpeed);
                    orbs.Add(new Orb
                    (
                        Position: s_random.NextDouble() * numLeds,
                        Velocity: s_random.Next(2) == 0 ? speed : -speed,
                        Age: 0,
                        Lifetime: s_minOrbLifetime + s_random.NextDouble() * (s_maxOrbLifetime - s_minOrbLifetime),
                        Color: s_random.NextDouble() < s_goldChance ? s_gold : s_spirit
                    ));
                }

                for (int i = 0; i < numLeds; i++)
                {
                    double wave = Math.Sin(2 * Math.PI * time / s_glowBreathSeconds + i * s_glowLedPhaseOffset);
                    double level = 0.6 + 0.4 * (wave + 1) / 2;

                    red[i] = s_forestGlow.Red * level;
                    green[i] = s_forestGlow.Green * level;
                    blue[i] = s_forestGlow.Blue * level;
                }

                for (int i = 0; i < orbs.Count; i++)
                {
                    var orb = orbs[i];
                    var intensity = Math.Sin(Math.PI * orb.Age / orb.Lifetime);

                    for (int y = 0; y < numLeds; y++)
                    {
                        var distance = (y - orb.Position) / s_orbRadius;
                        var falloff = Math.Exp(-distance * distance) * intensity;

                        red[y] = red[y] * (1 - falloff) + orb.Color.Red * falloff;
                        green[y] = green[y] * (1 - falloff) + orb.Color.Green * falloff;
                        blue[y] = blue[y] * (1 - falloff) + orb.Color.Blue * falloff;
                    }

                    orbs[i] = orb with
                    {
                        Position = orb.Position + orb.Velocity * IAnimation.FrameInterval,
                        Age = orb.Age + IAnimation.FrameInterval
                    };
                }

                orbs.RemoveAll(x => x.Age >= x.Lifetime);

                for (int i = 0; i < numLeds; i++)
                {
                    driver.SetLedColor(i, new LEDColor(
                        (int)Math.Min(255, red[i]),
                        (int)Math.Min(255, green[i]),
                        (int)Math.Min(255, blue[i])));
                }

                driver.Update(sleepSeconds: IAnimation.FrameInterval);
                time += IAnimation.FrameInterval;
            }
        }
    }
}
