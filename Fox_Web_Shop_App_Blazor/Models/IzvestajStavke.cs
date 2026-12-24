namespace Fox_Web_Shop_App_Blazor.Models
{
	// Rezultati izveštaja. Nisu EF entiteti (nemaju ključ), već se pune preko Database.SqlQuery<T>,
	// pa nema ni "spajanja" redova sa istom vrednošću kolone koja je ranije bila označena kao [Key].

	public class RacunPregled
	{
		public int Kasa { get; set; }
		public string Kasir { get; set; } = "";
		public int Broj { get; set; }
		public DateTime Datum { get; set; }
		public DateTime? VremeFiskalizacije { get; set; }
		public string VrstaPlacanja { get; set; } = "";
		public string Transakcija { get; set; } = "";
		public decimal Iznos { get; set; }
	}

	/// <summary>Jedna stavka računa za izveštaj "Trenutni promet".</summary>
	public class PrometStavka
	{
		public int Kasa { get; set; }
		public string Kasir { get; set; } = "";
		public DateTime? VremeUnosa { get; set; }
		public int SifraArtikla { get; set; }
		public string NazivArtikla { get; set; } = "";
		public decimal Kolicina { get; set; }
		public decimal ProdajnaCena { get; set; }
		public decimal Iznos { get; set; }
		public bool Brisanje { get; set; }
		public bool Fiskalizovano { get; set; }
	}

	/// <summary>Nabavka po lokaciji (tabela Nalepnica) i prodaja istog artikla za period.</summary>
	public class LokacijaPregled
	{
		public int SifraArtikla { get; set; }
		public string NazivArtikla { get; set; } = "";
		public string Lokacija { get; set; } = "";
		public int KolicinaUlaz { get; set; }
		public decimal KolicinaProdaja { get; set; }
		/// <summary>Cena iz Lager; null ako artikla nema u Lager.</summary>
		public decimal? Cena { get; set; }
	}

	/// <summary>Početna: promet po kasi, nefiskalizovano (NF) i po vrstama plaćanja.</summary>
	public class PlacanjePregled
	{
		public int Kasa { get; set; }
		public decimal NF { get; set; }
		public decimal Gotovina { get; set; }
		public decimal Kartica { get; set; }
		public decimal Cekovi { get; set; }
		public decimal Ostalo { get; set; }
		public decimal UkupnoZaKasu { get; set; }
	}
}
