namespace CrafterBox.Models.Plasma
{
    public sealed record PlasmaSettings(string SPIError,
                                        bool AutoStart,
                                        string SPIDevicePath,
                                        int NumberOfLeds,
                                        byte MaxBrightness,
                                        Shows[] Shows,
                                        Dictionary<AnimationKind, string>? Animations,
                                        Shows CurrentShow,
                                        AnimationKind CurrentAnimation,
                                        string CurrentColor,
                                        RunningShow? Running = null);

    public sealed record RunningShow(Shows Kind, string Value);
}
