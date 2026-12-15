namespace Fox_API_MP.Models
{
	// Podaci koje razmenjuje aplikacija za telefon (FOX_Loyalty_Android) sa centralnim serverom.
	// Spisak endpointa: FOX_Loyalty_Android\API_ENDPOINTI.md. Imena polja se salju malim pocetnim slovom
	// (prodavnica, zahtevId...), a aplikacija ih cita bez obzira na velika i mala slova.

	public class LoyaltyProdavnicaInfo
	{
		public int Sifra { get; set; }
		public string Naziv { get; set; } = "";
		public string? Mesto { get; set; }
	}

	public class LoyaltyAppSaglasnost
	{
		public string Verzija { get; set; } = "";
		public string Naslov { get; set; } = "";
		public string Tekst { get; set; } = "";
		public DateTime? VaziOd { get; set; }
	}

	public class LoyaltyAppRegistracija
	{
		public int Prodavnica { get; set; }
		public string? Ime { get; set; }
		public string? Prezime { get; set; }
		public string? Telefon { get; set; }
		public string? Email { get; set; }
		public string? SaglasnostVerzija { get; set; }
		public string? Uredjaj { get; set; }
	}

	public class LoyaltyAppPrijava
	{
		public int Prodavnica { get; set; }
		public string? Email { get; set; }
		public string? Uredjaj { get; set; }
	}

	public class LoyaltyAppPotvrda
	{
		public string? ZahtevId { get; set; }
		public string? Kod { get; set; }
	}

	public class LoyaltyAppKodPoslat
	{
		public string ZahtevId { get; set; } = "";
		public string Email { get; set; } = "";      // maskiran, npr. a****@primer.rs
		public int VaziMinuta { get; set; }
	}

	public class LoyaltyAppPrihvati
	{
		public string? Verzija { get; set; }
	}

	public class LoyaltyAppNalog
	{
		public int KupacId { get; set; }
		public string LoyaltyKod { get; set; } = "";
		public string? Ime { get; set; }
		public string? Prezime { get; set; }
		public string? Telefon { get; set; }
		public string? Email { get; set; }
		public int Prodavnica { get; set; }
		public string? ProdavnicaNaziv { get; set; }
		public bool Aktivan { get; set; }

		// stanje - isto pravilo kao IzracunajStanjeKupca u API-ju prodavnice (vaze samo tokeni tekuceg perioda)
		public int TokeniTekuci { get; set; }
		public string? Nivo { get; set; }
		public decimal Popust { get; set; }
		public DateTime? NivoVaziDo { get; set; }
		public string? SledeciNivo { get; set; }
		public int SledeciNivoPrag { get; set; }
		public int DoSledecegNivoa { get; set; }
		public DateTime? TekuciPeriodOd { get; set; }
		public DateTime? TekuciPeriodDo { get; set; }

		public string? SaglasnostVerzija { get; set; }
		public string? VazecaSaglasnostVerzija { get; set; }
	}

	public class LoyaltyAppPotvrdaOdgovor
	{
		public string Token { get; set; } = "";
		public LoyaltyAppNalog Nalog { get; set; } = new();
	}

	public class LoyaltyAppKupovina
	{
		public DateTime Datum { get; set; }
		public decimal Iznos { get; set; }        // uvek pozitivan; Refundacija kaze da li se oduzima
		public int Tokeni { get; set; }
		public bool Refundacija { get; set; }
	}

	public class LoyaltyAppNovost
	{
		public int Id { get; set; }
		public string Naslov { get; set; } = "";
		public string? Opis { get; set; }
		public string? Slika { get; set; }        // JPEG kao base64
		public int Sirina { get; set; }
		public int Visina { get; set; }
	}

	public class LoyaltyAppOdeljak
	{
		public string Naslov { get; set; } = "";
		public string Tekst { get; set; } = "";
	}

	public class LoyaltyAppNivo
	{
		public string Naziv { get; set; } = "";
		public int PragTokena { get; set; }
		public decimal Popust { get; set; }
	}

	public class LoyaltyAppUputstva
	{
		public List<LoyaltyAppOdeljak> Odeljci { get; set; } = new();
		public List<LoyaltyAppNivo> Nivoi { get; set; } = new();
		public DateTime? PeriodOd { get; set; }
		public DateTime? PeriodDo { get; set; }
	}

	// Rezultat servisa: Status = HTTP status (200 = uspeh), Poruka = tekst koji kupac vidi kad nije uspeh
	public class LoyaltyRezultat<T>
	{
		public int Status { get; set; } = 200;
		public string? Poruka { get; set; }
		public T? Podaci { get; set; }

		public bool Uspeh => Status >= 200 && Status < 300;
		public static LoyaltyRezultat<T> Ok(T podaci) => new() { Status = 200, Podaci = podaci };
		public static LoyaltyRezultat<T> Greska(int status, string poruka) => new() { Status = status, Poruka = poruka };
	}
}
