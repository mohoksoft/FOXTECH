namespace Fox_API_MP_Local.Models
{
	public static class Report
	{
		public static string? StartTime { get; set; } = "";
		public static string? Status { get; set; } = "";
		public static int NewProducts { get; set; } = 0;
		public static string? EndTime { get; set; } = "";
		public static string? NextRunTime { get; set; } = "";
	}

	public class OsnovniPodaci
	{
		public string? NazivRobneKuce { get; set; } = "";
		public string? NazivProdavnice { get; set; } = "";
		public string? Adresa { get; set; } = "";
		public string? Mesto { get; set; } = "";
		public string? PIB { get; set; } = "";
		public string? MaticniBroj { get; set; } = "";
	}
}
