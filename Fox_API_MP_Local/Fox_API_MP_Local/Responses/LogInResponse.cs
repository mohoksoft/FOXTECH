namespace Fox_API_MP_Local.Responses
{
	public class LogInResponse
	{
		public string Status { get; set; } = "OK";
		public string Message { get; set; } = "LogIn successful";
		public int NivoPristupa { get; set; } = 0;
		public string PFRBroj { get; set; } = string.Empty;
	}

	public class Prodavnica
	{
		public int Sifra { get; set; }
		public string? Naziv { get; set; }
		public bool Pasivan { get; set; } 
	}
}
