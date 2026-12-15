namespace Fox_API_MP.Models
{
	public class FiskalniRacun
	{
		public int Prodavnica { get; set; }
		public int Kasa { get; set; }
		public int Broj { get; set; }
		public string? Datum { get; set; }
		public int VrstaRacuna { get; set; }
		public int Transakcija { get; set; }
		public string? ReferentniDokument { get; set; } = string.Empty;
		public string? ReferentnoVreme { get; set; } = string.Empty;
		public int VrstaIdentifikacije { get; set; }
		public string? Identifikacija { get; set; } = string.Empty;
		public string? VremeFiskalizacije { get; set; } = string.Empty;
		public bool? Fiskalizovano { get; set; } = false;
		public List<FiskalniRacunStavka> Stavke { get; set; } = new List<FiskalniRacunStavka>();
		public double Iznos { get; set; }
		public bool Bekap { get; set; } = false;
		public int Kasir {  get; set; }
	}

	public class FiskalniRacunStavka
	{
		public int Prodavnica { get; set; }
		public int Kasa { get; set; }
		public int Broj { get; set; }
		public int RBR { get; set; }
		public int SifraArtikla { get; set; }
		public string? NazivArtikla { get; set; }
		public string? JedinicaMere { get; set; }
		public int PDVTarifa { get; set; }
		public float Kolicina { get; set; }
		public float Rabat { get; set; }
		public float Cena { get; set; }
		public float ProdajnaCena { get; set; }
		public float Iznos { get; set; }
		public string? VremeUnosa { get; set; }
		public bool Brisanje { get; set; } = false;
		public bool Bekap { get; set; } = false;
		// null = posiljalac (starija kasa / lokalni API) ne zna za IzvorRabata - tada se kolona ne dira
		// (novi red dobija podrazumevanu vrednost iz baze, 'Bez popusta'; postojeci zadrzava svoju).
		public string? IzvorRabata { get; set; }
	}

	public class Promet
	{
		public int Prodavnica { get; set; }
		public int Kasa { get; set; }
		public decimal ZbirFiskalizovano { get; set; }
		public decimal ZbirNeFiskalizovano { get; set; }
		public decimal UkupnoZaKasu { get; set; }
	}

	public class FRVrstaPlacanja
	{
		public int Prodavnica { get; set; }
		public int Kasa { get; set; }
		public int Broj { get; set; }
		public int VrstaPlacanja { get; set; }
		public double Iznos { get; set; }
		public string? Datum { get; set; }
	}

	public class PrometZaKnjigovodju
	{
		public DateTime Datum { get; set; }
		public int Kasa { get; set; }
		public int Sifra { get; set; }
		public string? BarCod { get; set; }
		public string? Naziv { get; set; }
		public decimal Kolicina { get; set; }
		public decimal ProdajnaCena { get; set; }
	}
}
