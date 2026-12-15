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

	// Jedan red iz tabele FRStavkeBekapLog (log bekapa stavki na udaljeni server)
	public class FRStavkaBekapLog
	{
		public long Id { get; set; }
		public DateTime Vreme { get; set; }
		public string? Status { get; set; }
		public string? Poruka { get; set; }
		public string? Url { get; set; }
		public int Prodavnica { get; set; }
		public int Kasa { get; set; }
		public int Broj { get; set; }
		public int Rbr { get; set; }
		public int SifraArtikla { get; set; }
		public string? NazivArtikla { get; set; }
		public decimal Cena { get; set; }
		public decimal ProdajnaCena { get; set; }
		public decimal Kolicina { get; set; }
		public decimal Rabat { get; set; }
		public decimal Iznos { get; set; }
		public int BrojPonavljanja { get; set; }   // koliko puta je ista stavka (Sifra, Kasa, Rbr, Broj) uspesno bekapovana u periodu
	}

	public class FRStavkeBekapDuplikatiIzvestaj
	{
		public string? Od { get; set; }
		public string? Do { get; set; }
		public List<FRStavkaBekapLog> Stavke { get; set; } = new();
		public string? Poruka { get; set; }       // greska (null = sve u redu)
	}
}
