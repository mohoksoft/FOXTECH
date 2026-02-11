namespace Fox_API_MP_Local.Models
{
	public class Popis
	{
		public int Broj { get; set; }
		public DateTime Datum { get; set; }
		public bool Knjizeno { get; set; }
	}

	public class  PopisStavke
	{
		public int Broj { get; set; }
		public DateTime Datum { get; set; }
		public string? Vreme { get; set; }
		public int SifraArtikla { get; set; }
		public string? Naziv { get; set; }
		public string? NazivKineski { get; set; }
		public decimal KolicinaPopis { get; set; }
		public decimal KolicinaUSistemu { get; set; }
		public int IDUredjaja { get; set; }
		public bool Knjizeno { get; set; }
		public decimal? Cena {  get; set; }

	}
}
