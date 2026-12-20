namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class NorthernLights : IAnimation
    {
        // Overall speed multiplier of the drifting and shimmering.
        private const double s_speed = 1.0;

        // Width of a curtain relative to the strip length.
        private const double s_curtainWidthRatio = 0.22;

        // Minimum curtain width in LEDs so short strips still show a soft shape.
        private const double s_minCurtainWidth = 3.0;

        // Strength of the shimmering rays (0 = none, 1 = full).
        private const double s_shimmer = 0.35;

        // Brightness of the faint glow between curtains (0..1).
        private const double s_baseGlow = 0.04;

        private const double s_frameInterval = IAnimation.FrameInterval / 4;

        private readonly record struct Curtain(
            double DriftSpeed,
            double DriftRange,
            double Phase,
            double SwellSpeed,
            double WidthScale,
            double Red,
            double Green,
            double Blue);

        private static readonly Curtain[] s_curtains =
        [
            new(0.11, 0.35, 0.0, 0.23, 1.0, 40, 255, 90),    // Green
            new(0.07, 0.40, 2.1, 0.17, 1.3, 0, 230, 170),    // Teal
            new(0.09, 0.30, 4.0, 0.29, 0.8, 120, 255, 60),   // Yellow-green
            new(0.05, 0.45, 1.0, 0.13, 0.9, 150, 40, 230),   // Violet
            new(0.06, 0.40, 5.2, 0.19, 0.6, 255, 40, 150),   // Magenta fringe
        ];

        public string Description => """
            Aurora borealis style animation. Several soft curtains of light (mostly green, with teal and
            violet/magenta accents) drift slowly along the strip, swell and fade, and shimmer with
            fast-moving vertical "rays". Overlapping curtains blend additively; gaps stay dark.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            int numLeds = driver.NumLeds;
            double baseWidth = Math.Max(numLeds * s_curtainWidthRatio, s_minCurtainWidth);
            double time = 0;
            var rgb = new double[3];

            while (!token.IsCancellationRequested)
            {
                for (int i = 0; i < numLeds; i++)
                {
                    rgb[0] = rgb[1] = rgb[2] = 0;

                    for (int c = 0; c < s_curtains.Length; c++)
                    {
                        var curtain = s_curtains[c];

                        double center = numLeds * (0.5 + curtain.DriftRange *
                            (Math.Sin(time * curtain.DriftSpeed * s_speed * 2 * Math.PI + curtain.Phase) * 0.7 +
                             Math.Sin(time * curtain.DriftSpeed * s_speed * 5.3 + curtain.Phase * 1.7) * 0.3));

                        double swell = 0.55 + 0.45 *
                            Math.Sin(time * curtain.SwellSpeed * s_speed + curtain.Phase * 2.3);

                        double width = baseWidth * curtain.WidthScale;
                        double d = (i - center) / width;
                        double intensity = Math.Exp(-d * d) * swell * swell;

                        // Rays: fast ripples travelling along the strip, different per curtain.
                        double ray = 0.5 + 0.5 *
                            Math.Sin(i * (0.7 + 0.13 * c) - time * (1.3 + 0.4 * c) * s_speed + curtain.Phase) *
                            Math.Sin(i * 0.31 + time * 0.8 * s_speed - curtain.Phase);
                        intensity *= 1 - s_shimmer + s_shimmer * ray;

                        // Violet and magenta accents stay subtle compared to the green core.
                        double weight = c >= 3 ? 0.6 : 1.0;

                        rgb[0] += curtain.Red * intensity * weight;
                        rgb[1] += curtain.Green * intensity * weight;
                        rgb[2] += curtain.Blue * intensity * weight;
                    }

                    driver.SetLedColor(i, new LEDColor(
                        ToByte(rgb[0] + 40 * s_baseGlow),
                        ToByte(rgb[1] + 255 * s_baseGlow),
                        ToByte(rgb[2] + 90 * s_baseGlow)));
                }

                driver.Update(sleepSeconds: s_frameInterval);
                time += s_frameInterval;
            }
        }

        private static int ToByte(double value) => (int)Math.Clamp(value, 0, 255);
    }
}
