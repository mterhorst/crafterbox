using System.Diagnostics.CodeAnalysis;

namespace CrafterBox.Interop.Inky
{
    public sealed class InkyHardware
    {
        [MemberNotNullWhen(false, nameof(Exception))]
        [MemberNotNullWhen(true, nameof(EEPROM))]
        [MemberNotNullWhen(true, nameof(Driver))]
        public bool IsAvailable => Exception is null;
        public Exception? Exception { get; private set; }
        public EEPROM? EEPROM { get; private set; }
        public InkyDriver? Driver { get; private set; }

        private readonly IServiceProvider _services;
        private readonly ILogger<InkyHardware> _logger;

        public InkyHardware(IServiceProvider services, ILogger<InkyHardware> logger)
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
                EEPROM = ActivatorUtilities.CreateInstance<EEPROM>(_services);
                Driver = ActivatorUtilities.CreateInstance<InkyDriver>(_services, EEPROM);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "InkyHardware initialization failed.");
                Exception = ex;
            }
        }
    }
}
