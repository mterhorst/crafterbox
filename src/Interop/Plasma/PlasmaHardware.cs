using System.Diagnostics.CodeAnalysis;

namespace CrafterBox.Interop.Plasma
{
    public sealed class PlasmaHardware
    {
        [MemberNotNullWhen(false, nameof(Exception))]
        [MemberNotNullWhen(true, nameof(Driver))]
        public bool IsAvailable => Exception is null;
        public Exception? Exception { get; private set; }
        public PlasmaDriver? Driver { get; private set; }

        private readonly IServiceProvider _services;
        private readonly ILogger<PlasmaHardware> _logger;

        public PlasmaHardware(IServiceProvider services, ILogger<PlasmaHardware> logger)
        {
            _services = services;
            _logger = logger;

            Initialize();
        }

        public void Initialize()
        {
            Exception = null;
            try
            {
                if (OperatingSystem.IsWindows())
                {
                    throw new PlatformNotSupportedException("Must not be running on Windows.");
                }

                Driver = ActivatorUtilities.CreateInstance<PlasmaDriver>(_services);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "PlasmaHardware initialization failed.");
                Exception = ex;
            }
        }
    }
}
