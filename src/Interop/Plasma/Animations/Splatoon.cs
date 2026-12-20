namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class Splatoon : IAnimation
    {
        private static readonly Random s_random = Random.Shared;

        // Target length of a game in seconds; the end game is guaranteed to finish shortly after this
        private const double s_gameDuration = 120.0;
        // Share of the game after which the leader takes over and the other player runs out of paint
        private const double s_endGameStartShare = 0.7;
        private const double s_loserStopShare = 0.85;

        // Seconds between two shots of the same player
        private const double s_minShotInterval = 0.4;
        private const double s_maxShotInterval = 0.9;
        private const double s_leaderShotInterval = 0.3;
        private const double s_leaderShotJitter = 0.3;

        // Splat radius relative to the strip length (minimum in LEDs); each shot varies around this
        private const double s_radiusRatio = 0.04;
        private const double s_minRadius = 2.0;
        private const double s_minRadiusScale = 0.7;
        private const double s_maxRadiusScale = 1.4;
        // How much larger the leader's splats become by the end of the game
        private const double s_leaderRadiusGrowth = 2.5;

        // Paint spreads outward from the point of impact, this many seconds per LED (capped so huge splats still finish)
        private const double s_spreadSecondsPerLed = 0.2;
        private const double s_maxSpreadDelay = 3.0;
        // Time constant, in seconds, of the color easing; limits how fast an LED can change color
        private const double s_colorEaseSeconds = 2.0;
        // Players need clearly distinguishable colors (euclidean RGB distance)
        private const double s_minColorDistance = 250;

        private const double s_victorySeconds = 6.0;
        private const double s_darkSeconds = 1.5;

        private enum Phase
        {
            Playing,
            Victory,
            FadingOut,
            Dark
        }

        private readonly record struct Player(LEDColor Color, double NextShot)
        {
            public bool Equals(Player other) => Color == other.Color;

            public override int GetHashCode() => Color.GetHashCode();
        }

        public string Description => """
            Two players with random colors fight over the strip, which is the map of the game, using paint
            guns. Each shot splashes paint that spreads smoothly outward and fades into the LEDs, and
            players can paint over each other's work. After a while the player in the lead takes over and
            paints the whole map; the strip then holds that color, fades to dark, and a new game starts
            with two new players.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            int numLeds = driver.NumLeds;
            double baseRadius = Math.Max(numLeds * s_radiusRatio, s_minRadius);
            double alpha = 1 - Math.Exp(-IAnimation.FrameInterval / s_colorEaseSeconds);

            var owner = new int[numLeds]; // 0 = unpainted, otherwise player number (1 or 2)
            var target = new LEDColor[numLeds];
            var startAt = new double[numLeds];
            var red = new double[numLeds];
            var green = new double[numLeds];
            var blue = new double[numLeds];
            var candidates = new List<int>(numLeds);

            Player[] players = NewPlayers();
            Player? leader = null;
            var phase = Phase.Dark;
            double now = 0;
            double gameStart = 0;
            double phaseStart = 0;

            while (!token.IsCancellationRequested)
            {
                double elapsed = now - gameStart;

                switch (phase)
                {
                    case Phase.Dark:
                        if (now - phaseStart >= s_darkSeconds)
                        {
                            players = NewPlayers();
                            leader = null;
                            Array.Clear(owner);
                            gameStart = now;
                            phase = Phase.Playing;
                            players[0] = players[0] with { NextShot = now + RandomShotInterval() };
                            players[1] = players[1] with { NextShot = now + RandomShotInterval() / 2 };
                        }
                        break;

                    case Phase.Playing:
                        if (leader is null && elapsed >= s_gameDuration * s_endGameStartShare)
                        {
                            leader = ChooseLeader(owner, players);
                        }

                        for (int p = 0; p < players.Length; p++)
                        {
                            var player = players[p];
                            bool isLeader = leader == player;
                            bool isLoser = leader is not null && !isLeader;
                            double endProgress = Math.Clamp(
                                (elapsed - s_gameDuration * s_endGameStartShare) / (s_gameDuration * (s_loserStopShare - s_endGameStartShare)), 0, 1);

                            if (now < player.NextShot || (isLoser && endProgress >= 1))
                            {
                                continue;
                            }

                            double radius = baseRadius * (s_minRadiusScale + s_random.NextDouble() * (s_maxRadiusScale - s_minRadiusScale));
                            double interval = RandomShotInterval();

                            if (isLeader)
                            {
                                double growth = Math.Clamp(
                                    (elapsed - s_gameDuration * s_endGameStartShare) / (s_gameDuration * (1 - s_endGameStartShare)), 0, 1);
                                // Past the planned duration the leader sprays the whole map, so the game always ends
                                radius = elapsed >= s_gameDuration ? numLeds : radius * (1 + s_leaderRadiusGrowth * growth);
                                interval = s_leaderShotInterval + s_random.NextDouble() * s_leaderShotJitter;
                            }
                            else if (isLoser)
                            {
                                radius *= 1 - 0.5 * endProgress;
                                interval /= 1 - endProgress;
                            }

                            int position = PickTarget(owner, p + 1, isLeader, candidates);
                            Shoot(owner, target, startAt, position, radius, p + 1, player.Color, now);
                            players[p] = player with { NextShot = now + interval };
                        }

                        if (leader is not null && owner[0] != 0 && Array.TrueForAll(owner, o => o == owner[0]) && IsSettled(red, green, blue, target, startAt, now))
                        {
                            phase = Phase.Victory;
                            phaseStart = now;
                        }
                        break;

                    case Phase.Victory:
                        if (now - phaseStart >= s_victorySeconds)
                        {
                            for (int i = 0; i < numLeds; i++)
                            {
                                target[i] = new LEDColor();
                                startAt[i] = now;
                            }

                            phase = Phase.FadingOut;
                        }
                        break;

                    case Phase.FadingOut:
                        if (IsSettled(red, green, blue, target, startAt, now))
                        {
                            phase = Phase.Dark;
                            phaseStart = now;
                        }
                        break;
                }

                for (int i = 0; i < numLeds; i++)
                {
                    if (now >= startAt[i])
                    {
                        red[i] = Ease(red[i], target[i].Red, alpha);
                        green[i] = Ease(green[i], target[i].Green, alpha);
                        blue[i] = Ease(blue[i], target[i].Blue, alpha);
                    }

                    driver.SetLedColor(i, new LEDColor((int)Math.Round(red[i]), (int)Math.Round(green[i]), (int)Math.Round(blue[i])));
                }

                driver.Update(sleepSeconds: IAnimation.FrameInterval);
                now += IAnimation.FrameInterval;
            }
        }

        private static Player[] NewPlayers()
        {
            var first = LEDColor.Random();
            LEDColor second;
            do
            {
                second = LEDColor.Random(first);
            }
            while (Distance(first, second) < s_minColorDistance);

            return [new Player(first, 0), new Player(second, 0)];
        }

        private static double Distance(LEDColor a, LEDColor b)
        {
            double r = a.Red - b.Red;
            double g = a.Green - b.Green;
            double bl = a.Blue - b.Blue;
            return Math.Sqrt(r * r + g * g + bl * bl);
        }

        private static double RandomShotInterval() =>
            s_minShotInterval + s_random.NextDouble() * (s_maxShotInterval - s_minShotInterval);

        private static Player ChooseLeader(int[] owner, Player[] players)
        {
            int first = owner.Count(o => o == 1);
            int second = owner.Count(o => o == 2);

            if (first == second)
            {
                return players[s_random.Next(players.Length)];
            }

            return first > second ? players[0] : players[1];
        }

        /// <summary>
        /// Picks where a player aims: mostly at unpainted or enemy territory, sometimes anywhere.
        /// The leader in the end game only aims at LEDs that are not yet its own, which guarantees the game finishes.
        /// </summary>
        private static int PickTarget(int[] owner, int playerNumber, bool isLeader, List<int> candidates)
        {
            candidates.Clear();

            if (!isLeader && s_random.NextDouble() < 0.2)
            {
                return s_random.Next(owner.Length);
            }

            bool preferUnpainted = !isLeader && s_random.NextDouble() < 0.5;
            for (int i = 0; i < owner.Length; i++)
            {
                if (preferUnpainted ? owner[i] == 0 : owner[i] != playerNumber)
                {
                    candidates.Add(i);
                }
            }

            if (candidates.Count == 0)
            {
                for (int i = 0; i < owner.Length; i++)
                {
                    if (owner[i] != playerNumber)
                    {
                        candidates.Add(i);
                    }
                }
            }

            return candidates.Count == 0 ? s_random.Next(owner.Length) : candidates[s_random.Next(candidates.Count)];
        }

        private static void Shoot(int[] owner, LEDColor[] target, double[] startAt, int position, double radius, int playerNumber, LEDColor color, double now)
        {
            int from = Math.Max(0, (int)Math.Ceiling(position - radius));
            int to = Math.Min(owner.Length - 1, (int)Math.Floor(position + radius));

            for (int i = from; i <= to; i++)
            {
                if (owner[i] == playerNumber)
                {
                    continue;
                }

                owner[i] = playerNumber;
                target[i] = color;
                startAt[i] = now + Math.Min(Math.Abs(i - position) * s_spreadSecondsPerLed, s_maxSpreadDelay);
            }
        }

        private static double Ease(double current, int goal, double alpha)
        {
            double next = current + (goal - current) * alpha;
            return Math.Abs(goal - next) < 1 ? goal : next;
        }

        private static bool IsSettled(double[] red, double[] green, double[] blue, LEDColor[] target, double[] startAt, double now)
        {
            for (int i = 0; i < target.Length; i++)
            {
                if (now < startAt[i] || red[i] != target[i].Red || green[i] != target[i].Green || blue[i] != target[i].Blue)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
