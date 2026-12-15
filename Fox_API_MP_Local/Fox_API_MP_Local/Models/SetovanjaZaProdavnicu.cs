namespace Fox_API_MP_Local.Models
{
	public class SetovanjaZaProdavnicu
	{
		public int Prodavnica { get; set; }
		public string? NazivProdavnice { get; set; }
		public int Vlasnik { get; set; }
		public string? NazivVlasnika { get; set; }
		public string? IpAdresaWEBServera { get; set; }
		public string? Mesto { get; set; }
		public string? Adresa { get; set; }
		public string? Pib { get; set; }
		public string? MaticniBroj { get; set; }
		public string? NazivBaze { get; set; }
		public string? EMailZaPromet { get; set; }
		public string? TerminZaPromet { get; set; }
		public string? EMailZaKnjigovodju { get; set; }
	}

	public class Kasa
	{
		public int Prodavnica { get; set; }	
		public int Sifra { get; set; }
		public string? Naziv { get; set; }
		public string? Lozinka { get; set; }
		public bool Pasivan { get; set; } = false;
	}

}
