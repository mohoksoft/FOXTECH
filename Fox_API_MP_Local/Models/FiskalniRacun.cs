namespace Fox_API_MP_Local.Models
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
	}

	public class Promet
	{
		public int Prodavnica { get; set; }
		public int Kasa { get; set; }
		public decimal ZbirFiskalizovano { get; set; }
		public decimal ZbirNeFiskalizovano { get; set; }
		public decimal UkupnoZaKasu { get; set; }
	}

	public class PrometPeriod
	{
		public int Prodavnica { get; set; }
		public int Kasa { get; set; }
		public int Sifra { get; set; }
		public string? NazivSrpski { get; set; }
		public string? NazivKineski { get; set; }
		public decimal PredhodnoStanje { get; set; }
		public string? LokacijaPredhodnogSTanja { get; set; }
        public decimal SumaUlaza { get; set; }
		public string? LokacijaStanjaUPeriodu { get; set; }
		public decimal SumaIzlaza { get; set; } = 0;
        public decimal ProdajaKolicina { get; set; }
		public decimal ProdajaIznos { get; set; }
        public decimal Stanje { get; set; }
	}

	public class PrometZaKnjigovodju
	{
		public DateTime Datum { get; set; }
		public int Kasa { get; set; }
		public int Sifra { get; set; }
		public string? BarCod { get; set; }
		public string? Naziv {  get; set; }
		public decimal Kolicina { get; set; }
		public decimal ProdajnaCena { get; set; }
	}
}
