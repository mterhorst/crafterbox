namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class EyeOfSauron : IAnimation
    {
        private static readonly Random s_random = Random.Shared;

        // Radius of the fiery iris relative to the strip length.
        private const double s_eyeRadiusRatio = 0.2;

        // Minimum eye radius in LEDs so short strips still show the shape.
        private const double s_minEyeRadius = 3.0;

        // Width of the slit pupil relative to the eye radius.
        private const double s_pupilWidth = 0.14;

        // How much the pupil dilates (0 = never).
        private const double s_pupilDilation = 0.25;

        // How far the eye may wander from the middle, relative to the strip length (0 = fixed in the middle).
        private const double s_gazeRange = 0.25;

        // Seconds between new gaze targets (random between min and max).
        private const double s_gazeIntervalMin = 6.0;
        private const double s_gazeIntervalMax = 12.0;

        // Seconds the eye takes to fade out at the old position, and again to fade in at the new one.
        private const double s_gazeFadeSeconds = 2.5;

        // Range (in eye radii from the eye center) over which the bright eye blends into the ember glow.
        private const double s_eyeCoreStart = 0.5;
        private const double s_eyeCoreEnd = 1.2;

        // Gradient position of the ember glow around the middle of the strip that remains while the eye is faded out.
        private const double s_glowPlateau = 0.9;

        // Strength of the flame flicker (0 = none).
        private const double s_flicker = 0.3;

        private const double s_frameInterval = IAnimation.FrameInterval / 4;

        // Gradient from the pupil rim outwards: position (in eye radii) and color.
        private static readonly (double Position, LEDColor Color)[] s_stops =
        [
            (0.00, new(255, 235, 140)),
            (0.35, new(255, 180,  30)),
            (0.70, new(255,  90,   0)),
            (1.10, new(200,  25,   0)),
            (1.60, new( 80,   5,   0)),
            (2.20, new(  8,   0,   0)),
        ];

        public string Description => """
            The Eye of Sauron as seen in the Lord of the Rings.
            The eye never blinks. It changes position by smoothly fading out and fading in again at the new
            spot. Only the bright eye fades; the red ember glow around the middle keeps burning.
            The pupil subtly dilates and the flames at the edges flicker.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            int numLeds = driver.NumLeds;
            double middle = (numLeds - 1) / 2.0;
            double radius = Math.Max(numLeds * s_eyeRadiusRatio, s_minEyeRadius);
            double fadeStep = s_frameInterval / s_gazeFadeSeconds;

            double time = 0;
            double gaze = middle;
            double nextGlance = NextGlanceInterval();
            double fade = 1;
            int fadeDirection = 0; // -1 fading out, +1 fading in, 0 steady

            while (!token.IsCancellationRequested)
            {
                if (fadeDirection == 0 && time >= nextGlance)
                {
                    fadeDirection = -1;
                }

                if (fadeDirection != 0)
                {
                    fade += fadeDirection * fadeStep;

                    if (fade <= 0)
                    {
                        fade = 0;
                        fadeDirection = 1;
                        gaze = middle + (s_random.NextDouble() * 2 - 1) * numLeds * s_gazeRange;
                    }
                    else if (fade >= 1)
                    {
                        fade = 1;
                        fadeDirection = 0;
                        nextGlance = time + NextGlanceInterval();
                    }
                }

                double visibility = SmoothStep(0, 1, fade);
                double pupil = s_pupilWidth * (1 + s_pupilDilation * Math.Sin(time * 0.7));
                double pulse = 1 + 0.06 * Math.Sin(time * 1.3);

                for (int i = 0; i < numLeds; i++)
                {
                    double eyeU = Math.Abs(i - gaze) / radius;
                    double glowU = Math.Abs(i - middle) / radius;

                    double flame = Math.Sin(i * 1.1 - time * 5.0) * 0.5
                        + Math.Sin(i * 0.47 + time * 3.1) * 0.3
                        + Math.Sin(i * 2.3 - time * 8.3) * 0.2;

                    // Ember glow: stays in place and keeps burning while the eye itself fades.
                    var glow = Sample(Math.Max(glowU - pupil, s_glowPlateau)) * (Flicker(flame, glowU) * pulse);

                    // Eye: slit pupil, white-hot rim and orange iris. Only this part fades.
                    double pupilMask = 0.03 + 0.97 * SmoothStep(pupil * 0.6, pupil * 1.4, eyeU);
                    var eye = Sample(Math.Max(eyeU - pupil, 0)) * (pupilMask * Flicker(flame, eyeU) * pulse);

                    double eyeWeight = (1 - SmoothStep(s_eyeCoreStart, s_eyeCoreEnd, eyeU)) * visibility;

                    driver.SetLedColor(i, LEDColor.Lerp(glow, eye, eyeWeight));
                }

                driver.Update(sleepSeconds: s_frameInterval);
                time += s_frameInterval;
            }
        }

        private static double NextGlanceInterval() =>
            s_gazeIntervalMin + s_random.NextDouble() * (s_gazeIntervalMax - s_gazeIntervalMin);

        private static double Flicker(double flame, double u) =>
            1 + s_flicker * flame * Math.Min(u, 1.5) / 1.5;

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

        private static double SmoothStep(double edge0, double edge1, double value)
        {
            double t = Math.Clamp((value - edge0) / (edge1 - edge0), 0, 1);
            return t * t * (3 - 2 * t);
        }
    }
}
