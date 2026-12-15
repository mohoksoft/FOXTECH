namespace Fox_API_MP_Local
{
	public class BackgroundTaskService(ILogger<BackgroundTaskService> logger) : IHostedService, IDisposable
	{
		private Timer? _timer;

		public Task StartAsync(CancellationToken cancellationToken)
		{
			logger.LogInformation("Background service starting...");

			// Run immediately, then every 5 minutes
			_timer = new Timer(DoWork!, null, TimeSpan.Zero, TimeSpan.FromMinutes(5));

			return Task.CompletedTask;
		}

		private void DoWork(object state)
		{
			logger.LogInformation("Background task running at: {time}", DateTimeOffset.Now);

			// TODO: Your periodic task logic here
		}

		public Task StopAsync(CancellationToken cancellationToken)
		{
			logger.LogInformation("Background service stopping...");

			_timer?.Change(Timeout.Infinite, 0);

			return Task.CompletedTask;
		}

		public void Dispose()
		{
			_timer?.Dispose();
		}
	}

}
