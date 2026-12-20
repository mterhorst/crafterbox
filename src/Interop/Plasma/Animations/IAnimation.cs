using CrafterBox.Models.Plasma;

namespace CrafterBox.Interop.Plasma.Animations
{
    public interface IAnimation
    {
        public static readonly AnimationKind[] AllAnimations = Enum.GetValues<AnimationKind>();

        public static readonly Dictionary<AnimationKind, IAnimation> AnimationTypes = new()
        {
            { AnimationKind.BigPulse, new BigPulse() },
            { AnimationKind.Breathing, new Breathing() },
            { AnimationKind.Chase, new Chase() },
            { AnimationKind.Comet, new Comet() },
            { AnimationKind.Confetti, new Confetti() },
            { AnimationKind.CyberpunkWave, new CyberpunkWave() },
            { AnimationKind.DualLarsonScanner, new DualLarsonScanner() },
            { AnimationKind.EyeOfSauron, new EyeOfSauron() },
            { AnimationKind.Fire, new Fire() },
            { AnimationKind.GradientDrift, new GradientDrift() },
            { AnimationKind.Halloween, new Halloween() },
            { AnimationKind.KingsDay, new KingsDay() },
            { AnimationKind.MeteorRain, new MeteorRain() },
            { AnimationKind.NorthernLights, new NorthernLights() },
            { AnimationKind.NewtonsCradle, new NewtonsCradle() },
            { AnimationKind.OceanShimmer, new OceanShimmer() },
            { AnimationKind.Portal, new Portal() },
            { AnimationKind.Prism, new Prism() },
            { AnimationKind.Rainbow, new Rainbow() },
            { AnimationKind.SegmentedBreathing, new SegmentedBreathing() },
            { AnimationKind.SolarFlare, new SolarFlare() },
            { AnimationKind.SpiritLight, new SpiritLight() },
            { AnimationKind.Splatoon, new Splatoon() },
            { AnimationKind.SunriseSunset, new SunriseSunset() },
            { AnimationKind.Twinkle, new Twinkle() },
            { AnimationKind.Zipper, new Zipper() },
        };

        /// <summary>
        /// The interval, in seconds, between animation frame updates.
        /// </summary>
        public const double FrameInterval = 0.1;

        string Description { get; }

        void RunAnimation(PlasmaDriver driver, CancellationToken token);
    }
}
