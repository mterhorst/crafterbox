namespace CrafterBox.Interop.Plasma.Animations
{
    public sealed class Zipper : IAnimation
    {
        // Seconds the whole strip takes to fade out after the hold
        private const double s_fadeOutSeconds = 1.2;

        // Delay between each step outward, as a multiple of the base frame interval
        private const double s_stepIntervalScale = 5.0;
        // Seconds each LED takes to fade in once the zipper reaches it
        private const double s_fadeInSeconds = 0.8;
        // Seconds the fully lit strip is held before going dark
        private const double s_holdSeconds = 1.5;
        // Seconds the strip stays dark before the next color starts
        private const double s_darkSeconds = 0.75;

        public string Description => """
            A random palette color opens outward from the middle of the strip like a zipper until every
            LED is lit, holds briefly, then the strip goes dark and the next color begins.
            """;

        public void RunAnimation(PlasmaDriver driver, CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                var color = LEDColor.Random();

                int mid = driver.NumLeds / 2;
                int steps = (driver.NumLeds + 1) / 2;
                double stepSeconds = IAnimation.FrameInterval * s_stepIntervalScale;
                double totalSeconds = (steps - 1) * stepSeconds + s_fadeInSeconds;

                for (double elapsed = 0; elapsed < totalSeconds && !token.IsCancellationRequested; elapsed += IAnimation.FrameInterval)
                {
                    for (int i = 0; i < driver.NumLeds; i++)
                    {
                        int step = i < mid ? mid - 1 - i : i - mid;
                        double t = Math.Clamp((elapsed - step * stepSeconds) / s_fadeInSeconds, 0.0, 1.0);
                        double level = t * t * (3.0 - 2.0 * t);

                        driver.SetLedColor(i, new LEDColor(
                            (int)(color.Red * level),
                            (int)(color.Green * level),
                            (int)(color.Blue * level)));
                    }

                    driver.Update(sleepSeconds: IAnimation.FrameInterval);
                }

                for (int i = 0; i < driver.NumLeds; i++)
                {
                    driver.SetLedColor(i, color);
                }

                driver.Update(sleepSeconds: s_holdSeconds);

                for (double elapsed = 0; elapsed < s_fadeOutSeconds && !token.IsCancellationRequested; elapsed += IAnimation.FrameInterval)
                {
                    double t = Math.Clamp(elapsed / s_fadeOutSeconds, 0.0, 1.0);
                    double level = 1.0 - t * t * (3.0 - 2.0 * t);

                    for (int i = 0; i < driver.NumLeds; i++)
                    {
                        driver.SetLedColor(i, new LEDColor(
                            (int)(color.Red * level),
                            (int)(color.Green * level),
                            (int)(color.Blue * level)));
                    }

                    driver.Update(sleepSeconds: IAnimation.FrameInterval);
                }

                driver.Fill();
                driver.Update(sleepSeconds: s_darkSeconds);
            }
        }
    }
}
