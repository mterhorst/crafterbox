namespace CrafterBox.Services
{
    public sealed class SplitRecordFileService : BackgroundService
    {
        private readonly ObsService _obs;
        private readonly ILogger<SplitRecordFileService> _logger;

        private Timer? _timer;

        public SplitRecordFileService(ObsService obs,
                                      ILogger<SplitRecordFileService> logger)
        {
            _obs = obs;
            _logger = logger;
        }

        //[DebuggerStepThrough]
        protected override Task ExecuteAsync(CancellationToken bgToken)
        {
            var now = DateTime.Now;
            var nextMidnight = now.Date.AddDays(1);
            var initialDelay = nextMidnight - now;

            _timer = new Timer(async _ =>
            {
                if (!_obs.IsObsRunning)
                {
                    await _obs.LaunchApp();
                }

                try
                {
                    await using var wsSession = await _obs.GetSession() ?? throw _obs.Exception!;
                    await wsSession.SplitRecordFile(bgToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error running scheduled task");
                }
            }, state: null, initialDelay, TimeSpan.FromDays(1));

            return Task.CompletedTask;
        }

        public override void Dispose()
        {
            _timer?.Dispose();
        }
    }
}
