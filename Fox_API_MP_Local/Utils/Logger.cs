using System;
using System.IO;
using System.Text;

namespace Fox_API_MP_Local
{
	

	public static class LoggerFile
	{
		private static readonly object _lock = new object();

		private static readonly string _logDir = Path.Combine(AppContext.BaseDirectory, "logs");

		private static readonly string _logFile = Path.Combine(_logDir, $"update_{DateTime.Now.ToString("yyyyMMdd")}.log");

		public static void Log(string message)
		{
			Write("INFO", message);
		}

		public static void Error(string message, Exception? ex = null)
		{
			var full = ex == null ? message : $"{message}\n{ex}";
			Write("ERROR", full);
		}

		private static void Write(string level, string message)
		{
			try
			{
				lock (_lock)
				{
					Directory.CreateDirectory(_logDir);

					var line =
						$"{DateTime.Now.ToString("yyyyMMdd-HH:mm")} [{level}] {message}";

					File.AppendAllText( _logFile, line + Environment.NewLine, Encoding.UTF8);
				}
			}
			catch
			{
				// nikad ne ruši aplikaciju zbog loga
			}
		}
	}

}
