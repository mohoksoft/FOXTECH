namespace Fox_API_MP_Local.Responses
{
	public class Response
	{
		public string Status { get; set; } = "OK";
		public string Message { get; set; } = "Success";
	}


	public class Translated
	{
		public string? Srpski { get; set; }
		public string? Kineski { get; set; }
		public string? Engleski { get; set; }
	}

	public class ScriptResponse
	{
		public string? Name { get; set; }
		public string? Script { get; set; }
	}
}
