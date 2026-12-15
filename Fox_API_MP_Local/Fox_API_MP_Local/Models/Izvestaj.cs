namespace Fox_API_MP_Local.Models
{
	// Rezultat statistickog izvestaja (Prodavnica -> Promet). Kolone su na srpskom (Prodavnica ih prevodi),
	// Tipovi: "tekst", "broj" (ceo broj), "iznos" (decimalni), "procenat" (naziv kolone se zavrsava sa %), "datum".
	public class Izvestaj
	{
		public string? Vrsta { get; set; }
		public List<string> Kolone { get; set; } = new();
		public List<string> Tipovi { get; set; } = new();
		public List<object?[]> Redovi { get; set; } = new();
		public string? Poruka { get; set; }       // greska (null = sve u redu)
	}

	// Prodavnica salje tabelu koja je na ekranu (vec prevedena), API pravi .xlsx
	public class IzvestajExcelZahtev
	{
		public string? Naslov { get; set; }
		public string? Podnaslov { get; set; }
		public List<string> Kolone { get; set; } = new();
		public List<string> Tipovi { get; set; } = new();
		public List<object?[]> Redovi { get; set; } = new();
	}
}
