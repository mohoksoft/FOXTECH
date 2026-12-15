namespace Fox_API_MP_Local.Utils
{
	public class FileLogger : IFileLogger
	{
		private readonly string _logDirectory;
		private static readonly SemaphoreSlim _semaphore = new SemaphoreSlim(1, 1);

		public FileLogger(IWebHostEnvironment env)
		{
			_logDirectory = Path.Combine(env.ContentRootPath, "Logs");

			if (!Directory.Exists(_logDirectory))
				Directory.CreateDirectory(_logDirectory);
		}

		public async Task LogAsync(string message)
		{
			string filePath = Path.Combine(_logDirectory,
				$"log_{DateTime.Now:yyyyMMdd}.txt");

			string logLine = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} | {message}{Environment.NewLine}";

			await _semaphore.WaitAsync();

			try
			{
				await File.AppendAllTextAsync(filePath, logLine);
			}
			finally
			{
				_semaphore.Release();
			}
		}
	}


	public interface IFileLogger
	{
		Task LogAsync(string message);
	}

}
