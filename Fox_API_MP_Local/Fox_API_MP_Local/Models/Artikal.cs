namespace Fox_API_MP_Local.Models
{
	public class Artikal
	{
		public int Prodavnica { get; set; } = 0;
		public int Grupa { get; set; } = 0;
		public int Sifra { get; set; }
		public string? NazivSrpski { get; set; }
		public string? NazivKineski { get; set; }
		public string? Opis { get; set; }
		public string? KataloskiBroj { get; set; } = string.Empty;
		public string? BarCod { get; set; } = string.Empty;
		public string? JedinicaMere { get; set; }
		public int TipPoreskeStope { get; set; }
		public bool Pasivan { get; set; }
		public decimal Cena { get; set; } = 0;
		public decimal Zaliha { get; set; } = 0;
		public decimal Popust { get; set; }
		public bool PopustAktivan { get; set; }
	}

	public class Sifarnik
	{
		public int Sifra { get; set; } = 0;
		public string? NazivSrpski { get; set; }
		public string? NazivKineski { get; set; }
		public bool Pasivan { get; set; } = false;
		public int Stopa { get; set; } = 0;

	}

	public class ArtikalPopis
	{
		public int IDStavke { get; set; } = 0;
		public int BrojPopisa { get; set; } = 0;
		public int SifraArtikla { get; set; } = 0;
		public int KolicinaPopis { get; set; } = 0;
		public string? Naziv { get; set; }
		public string? NazivKineski { get; set; }
		public bool Knjizeno { get; set; } = false;
		public DateTime Datum { get; set; }
		public DateTime Vreme { get; set; }
		public int IDUredjaja { get; set; } = 0;
		public string? BarCode { get; set; }
		public decimal? Cena { get; set; }

	}
}
