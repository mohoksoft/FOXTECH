namespace Fox_API_MP_Local.Models
{
	// Zapis iz tabele ArtikliPopust (fiksni popust na artikal).
	// Kljuc je (Prodavnica, SifraArtikla) - jedan zapis po artiklu, ne brise se, samo se menja i ukljucuje/iskljucuje.
	public class ArtikalPopust
	{
		public int Prodavnica { get; set; }
		public int SifraArtikla { get; set; }
		public string? NazivSrpski { get; set; }
		public string? NazivKineski { get; set; }
		public decimal Cena { get; set; }
		public decimal Rabat { get; set; }
		public decimal ProdajnaCena { get; set; }
		public DateTime? Aktivacija { get; set; }
		public bool Aktivan { get; set; }
		public DateTime? VremeSinhronizacije { get; set; }
		// Ko je napravio izmenu - ne cuva se u ArtikliPopust, samo u ArtikliPopustIstorija
		public string? Korisnik { get; set; }
	}

	// Zapis iz tabele ArtikliPopustIstorija - jedna izmena popusta (vrednosti posle i pre izmene)
	public class ArtikalPopustIstorija
	{
		public int Id { get; set; }
		public int Prodavnica { get; set; }
		public int SifraArtikla { get; set; }
		public string? NazivSrpski { get; set; }
		public DateTime VremeIzmene { get; set; }
		public string? VrstaIzmene { get; set; }
		public string? Korisnik { get; set; }
		public decimal? Cena { get; set; }
		public decimal? Rabat { get; set; }
		public decimal? ProdajnaCena { get; set; }
		public DateTime? Aktivacija { get; set; }
		public bool Aktivan { get; set; }
		public decimal? StaraCena { get; set; }
		public decimal? StariRabat { get; set; }
		public decimal? StaraProdajnaCena { get; set; }
		public DateTime? StaraAktivacija { get; set; }
		public bool? StariAktivan { get; set; }
	}
}
