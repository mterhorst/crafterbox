namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class Portal : IAnimation
    {
        private static readonly Random s_random = Random.Shared;

        // Length of one game in seconds, including the fade in and fade out
        private const double s_gameDuration = 120.0;
        private const double s_portalFadeInSeconds = 3.0;
        private const double s_projectileFadeInSeconds = 1.5;
        private const double s_fadeOutSeconds = 3.0;
        private const double s_darkSeconds = 1.5;

        private const double s_projectileLedsPerSecond = 2.5;
        private const double s_trailSeconds = 1.2;
        private const double s_projectileRadius = 0.8;
        // The projectile may not look like a portal
        private const double s_minProjectileColorDistance = 150;

        // Portals are spread over equal segments of the strip, each portal needs at least this much room
        private const double s_minPortalRoom = 10.0;
        private const double s_roomRatio = 0.1;
        private const int s_minPairs = 3;
        private const int s_maxPairs = 4;

        // Portal glow: a bright core on a hard edge on the closed side, and a long glow that streams out of the open side
        private const double s_coreRadius = 0.8;
        private const double s_wallRadius = 0.45;
        private const double s_openReach = 6.0;
        private const double s_openStrength = 0.9;
        private const double s_coreWhitening = 0.25;
        // Slow ripples travelling out of the opening show the direction without flickering
        private const double s_rippleWavelength = 4.0;
        private const double s_ripplePeriodSeconds = 3.0;
        private const double s_rippleDepth = 0.25;
        // Slow breathing of the portals so they feel alive without flickering
        private const double s_breathSeconds = 7.0;
        private const double s_breathDepth = 0.1;
        // Gentle swell of both portals of a pair when the projectile travels through them
        private const double s_useRiseSeconds = 0.3;
        private const double s_useDecaySeconds = 0.8;
        private const double s_useStrength = 0.3;

        private const double s_epsilon = 1e-9;
        private const int s_maxMoveEvents = 16;

        private static readonly LEDColor s_blue = new(0, 110, 255);
        private static readonly LEDColor s_orange = new(255, 100, 0);

        /// <summary>
        /// A portal is a surface at <paramref name="Position"/> that is open towards <paramref name="Facing"/> (-1 or 1).
        /// </summary>
        private readonly record struct Gate(double Position, int Facing, LEDColor Color, int Partner);

        private readonly record struct TrailPoint(double Position, double Age);

        public string Description => """
            A slow projectile drifts along the strip while pairs of blue and orange portals glow softly in the
            background. Portals are open on one side only: when the projectile enters a portal from its open
            side it instantly comes out of the linked portal, leaving through that portal's open side in the
            same way as in the game. Hitting the closed side of a portal or the end of the strip bounces it
            back. The pairs are laid out so that the projectile works its way through every portal in turn.
            a new projectile color.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            int numLeds = driver.NumLeds;
            var red = new double[numLeds];
            var green = new double[numLeds];
            var blue = new double[numLeds];
            var projectile = new double[numLeds];
            var trail = new List<TrailPoint>();
            double step = s_projectileLedsPerSecond * IAnimation.FrameInterval;
            double totalSeconds = s_gameDuration + s_fadeOutSeconds + s_darkSeconds;

            while (!token.IsCancellationRequested)
            {
                var portals = CreatePortals(numLeds);
                var lastUsed = new double[portals.Length];
                Array.Fill(lastUsed, double.NegativeInfinity);
                var phases = new double[portals.Length];
                for (int p = 0; p < phases.Length; p++)
                {
                    phases[p] = s_random.NextDouble() * Math.Tau;
                }

                var projectileColor = RandomProjectileColor();
                var spawn = portals[s_random.Next(portals.Length)];
                double position = spawn.Position;
                int direction = spawn.Facing;
                bool spawned = false;
                trail.Clear();

                double time = 0;
                while (time < totalSeconds && !token.IsCancellationRequested)
                {
                    double fadeOut = 1 - SmoothStep((time - s_gameDuration) / s_fadeOutSeconds);
                    double portalFade = SmoothStep(time / s_portalFadeInSeconds) * fadeOut;
                    double projectileFade = SmoothStep((time - s_portalFadeInSeconds) / s_projectileFadeInSeconds) * fadeOut;

                    if (time >= s_portalFadeInSeconds)
                    {
                        if (spawned)
                        {
                            Move(portals, lastUsed, numLeds, time, ref position, ref direction, step);
                        }

                        spawned = true;
                        trail.Add(new TrailPoint(position, 0));
                    }

                    Array.Clear(red);
                    Array.Clear(green);
                    Array.Clear(blue);
                    Array.Clear(projectile);

                    for (int p = 0; p < portals.Length; p++)
                    {
                        var portal = portals[p];
                        double sinceUse = time - Math.Max(lastUsed[p], lastUsed[portal.Partner]);
                        double use = sinceUse < s_useRiseSeconds
                            ? SmoothStep(sinceUse / s_useRiseSeconds)
                            : Math.Exp(-(sinceUse - s_useRiseSeconds) / s_useDecaySeconds);
                        double breath = 1 - s_breathDepth + s_breathDepth * Math.Sin(Math.Tau * time / s_breathSeconds + phases[p]);
                        double intensity = portalFade * (breath + s_useStrength * use);

                        for (int i = 0; i < numLeds; i++)
                        {
                            double distance = i - portal.Position;
                            double front = distance * portal.Facing;
                            // The closed side ends in a sharp edge like a wall, nothing leaks out of it
                            double core = Math.Exp(-Square(distance / (front >= 0 ? s_coreRadius : s_wallRadius)));
                            double glow = 0;
                            if (front > 0)
                            {
                                double reach = Math.Max(0, 1 - front / s_openReach);
                                double ripple = 1 - s_rippleDepth + s_rippleDepth * Math.Sin(Math.Tau * (front / s_rippleWavelength - time / s_ripplePeriodSeconds));
                                glow = s_openStrength * reach * reach * ripple;
                            }

                            double level = Math.Min(1, Math.Max(core, glow)) * intensity;
                            var color = LEDColor.Lerp(portal.Color, new LEDColor(255, 255, 255), s_coreWhitening * core);

                            red[i] += color.Red * level;
                            green[i] += color.Green * level;
                            blue[i] += color.Blue * level;
                        }
                    }

                    // The trail is drawn from the recorded path, so it splits naturally when the projectile travels through a portal
                    foreach (var point in trail)
                    {
                        double brightness = Square(1 - point.Age / s_trailSeconds);
                        for (int i = 0; i < numLeds; i++)
                        {
                            double value = brightness * Math.Exp(-Square((i - point.Position) / s_projectileRadius));
                            projectile[i] = Math.Max(projectile[i], value);
                        }
                    }

                    for (int i = 0; i < numLeds; i++)
                    {
                        double level = projectile[i] * projectileFade;
                        red[i] += projectileColor.Red * level;
                        green[i] += projectileColor.Green * level;
                        blue[i] += projectileColor.Blue * level;

                        driver.SetLedColor(i, new LEDColor(
                            (int)Math.Min(255, red[i]),
                            (int)Math.Min(255, green[i]),
                            (int)Math.Min(255, blue[i])));
                    }

                    for (int t = 0; t < trail.Count; t++)
                    {
                        trail[t] = trail[t] with { Age = trail[t].Age + IAnimation.FrameInterval };
                    }

                    trail.RemoveAll(x => x.Age >= s_trailSeconds);

                    driver.Update(sleepSeconds: IAnimation.FrameInterval);
                    time += IAnimation.FrameInterval;
                }
            }
        }

        /// <summary>
        /// Moves the projectile along the strip, handling every portal and wall it meets on the way.
        /// </summary>
        private static void Move(Gate[] portals, double[] lastUsed, int numLeds, double time, ref double position, ref int direction, double distance)
        {
            double last = numLeds - 1;

            for (int guard = 0; guard < s_maxMoveEvents && distance > s_epsilon; guard++)
            {
                double nearest = distance;
                int hit = -1;
                bool hitWall = false;

                double wall = direction > 0 ? last - position : position;
                if (wall <= nearest)
                {
                    nearest = wall;
                    hitWall = true;
                }

                for (int i = 0; i < portals.Length; i++)
                {
                    double ahead = (portals[i].Position - position) * direction;
                    if (ahead > s_epsilon && ahead < nearest)
                    {
                        nearest = ahead;
                        hit = i;
                        hitWall = false;
                    }
                }

                position += direction * nearest;
                distance -= nearest;

                if (hit >= 0)
                {
                    var portal = portals[hit];

                    if (direction == -portal.Facing)
                    {
                        // Entered through the open side: leave the partner through its open side
                        var exit = portals[portal.Partner];
                        position = exit.Position;
                        direction = exit.Facing;
                        lastUsed[hit] = time;
                        lastUsed[portal.Partner] = time;
                    }
                    else
                    {
                        // The closed side of a portal is just a wall
                        direction = -direction;
                    }
                }
                else if (hitWall)
                {
                    direction = -direction;
                }
            }
        }

        /// <summary>
        /// Creates the portals as a ring of chambers. A chamber is two portals that open towards each other, so the
        /// projectile bounces inside it until it enters the portal on its way and comes out of the linked portal.
        /// The pairs link the chambers one after the other in a random cyclic order, with a random entry side, which makes
        /// the route a single loop through every portal: no pair can be skipped and none is visited twice per loop.
        /// Portals at index 2n and 2n + 1 are partners, one of them blue and the other orange.
        /// </summary>
        private static Gate[] CreatePortals(int numLeds)
        {
            double room = Math.Max(s_minPortalRoom, numLeds * s_roomRatio);
            int maxPairs = Math.Clamp((int)(numLeds / room) / 2, s_minPairs, s_maxPairs);
            int pairs = s_random.Next(s_minPairs, maxPairs + 1);
            double slot = (numLeds - 1) / (double)pairs;

            // Each chamber sits in its own slot, with its two portals in the outer part of the slot
            var leftPositions = new double[pairs];
            var rightPositions = new double[pairs];
            var entersLeft = new bool[pairs];
            for (int c = 0; c < pairs; c++)
            {
                leftPositions[c] = (c + 0.15 + s_random.NextDouble() * 0.15) * slot;
                rightPositions[c] = (c + 0.7 + s_random.NextDouble() * 0.15) * slot;
                entersLeft[c] = s_random.Next(2) == 0;
            }

            var cycle = Enumerable.Range(0, pairs).ToArray();
            s_random.Shuffle(cycle);

            var portals = new Gate[pairs * 2];
            for (int i = 0; i < pairs; i++)
            {
                int from = cycle[i];
                int to = cycle[(i + 1) % pairs];

                // Leave the chamber on the side it was not entered, and enter the next one on its entry side
                bool exitLeft = !entersLeft[from];
                double exitPosition = exitLeft ? leftPositions[from] : rightPositions[from];
                int exitFacing = exitLeft ? 1 : -1;
                double entryPosition = entersLeft[to] ? leftPositions[to] : rightPositions[to];
                int entryFacing = entersLeft[to] ? 1 : -1;

                bool exitIsBlue = s_random.Next(2) == 0;
                portals[i * 2] = new Gate(exitIsBlue ? exitPosition : entryPosition, exitIsBlue ? exitFacing : entryFacing, s_blue, i * 2 + 1);
                portals[i * 2 + 1] = new Gate(exitIsBlue ? entryPosition : exitPosition, exitIsBlue ? entryFacing : exitFacing, s_orange, i * 2);
            }

            return portals;
        }

        private static LEDColor RandomProjectileColor()
        {
            LEDColor color;
            do
            {
                color = LEDColor.Random();
            }
            while (Distance(color, s_blue) < s_minProjectileColorDistance || Distance(color, s_orange) < s_minProjectileColorDistance);

            return color;
        }

        private static double Distance(LEDColor a, LEDColor b) =>
            Math.Sqrt(Square(a.Red - b.Red) + Square(a.Green - b.Green) + Square(a.Blue - b.Blue));

        private static double Square(double value) => value * value;

        private static double SmoothStep(double t)
        {
            t = Math.Clamp(t, 0, 1);
            return t * t * (3 - 2 * t);
        }
    }
}
