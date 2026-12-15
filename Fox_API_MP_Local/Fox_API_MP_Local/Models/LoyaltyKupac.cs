using Fox_API_MP_Local.Responses;

namespace Fox_API_MP_Local.Models
{
	// Zapis iz tabele LoyaltyKupci - kupac u loyalty programu prodavnice
	public class LoyaltyKupac
	{
		public int Id { get; set; }                  // 0 = novi kupac
		public int Prodavnica { get; set; }
		public string? LoyaltyKod { get; set; }      // FXK + prodavnica (3) + ID (7); dodeljuje API
		public string? Ime { get; set; }
		public string? Prezime { get; set; }
		public string? Telefon { get; set; }
		public string? Email { get; set; }
		public DateTime? DatumRegistracije { get; set; }
		public DateTime? SaglasnostDatum { get; set; }
		public string? SaglasnostVerzija { get; set; } // obavezna pri unosu novog kupca
		public bool Aktivan { get; set; } = true;
		public bool Anonimizovan { get; set; }
		public string? Korisnik { get; set; }          // ko pravi izmenu
		public DateTime? VremeIzmene { get; set; }

		// ---- Stanje (racuna API iz racuna i obracunskih perioda; ne cuva se u LoyaltyKupci) ----
		public int TokeniTekuci { get; set; }          // tokeni u tekucem periodu
		public int TokeniProsli { get; set; }          // tokeni u proslom periodu
		public string? Nivo { get; set; }              // vazeci nivo (null = bez nivoa)
		public decimal Popust { get; set; }            // popust po tekucim pravilima (0 ako je kupac neaktivan)
		public string? NivoIzPerioda { get; set; }     // TEKUCI (od 14.11.2026 nivo zavisi samo od tekuceg perioda)
		public DateTime? NivoVaziDo { get; set; }
		public string? SledeciNivo { get; set; }       // sledeci nivo po tekucim pravilima (null = najvisi)
		public int DoSledecegNivoa { get; set; }       // koliko tokena u tekucem periodu fali do sledeceg nivoa
		public DateTime? TekuciPeriodOd { get; set; }
		public DateTime? TekuciPeriodDo { get; set; }
		public DateTime? ProsliPeriodOd { get; set; }
		public DateTime? ProsliPeriodDo { get; set; }
	}

	// Racun kupca iz pogleda vLoyaltyTokeni (prodaja +tokeni, refundacija -tokeni)
	public class LoyaltyKupovina
	{
		public int KupacId { get; set; }
		public int Prodavnica { get; set; }
		public int Kasa { get; set; }
		public int Broj { get; set; }
		public DateTime Datum { get; set; }
		public DateTime DatumObracuna { get; set; }   // za refundaciju: datum originalnog racuna
		public int Transakcija { get; set; }          // 1 = prodaja, 2 = refundacija
		public bool Fiskalizovano { get; set; }
		public decimal Iznos { get; set; }
		public int Tokeni { get; set; }
		public string? LoyaltyNivo { get; set; }      // nivo na racunu (u trenutku kupovine)
		public decimal? LoyaltyPopust { get; set; }
		public int? OriginalKasa { get; set; }
		public int? OriginalBroj { get; set; }
		public DateTime? PeriodOd { get; set; }        // obracunski period u koji ulaze tokeni
		public DateTime? PeriodDo { get; set; }
	}

	// Zapis iz tabele LoyaltyKupciIstorija
	public class LoyaltyKupacIstorija
	{
		public int Id { get; set; }
		public int KupacId { get; set; }
		public int Prodavnica { get; set; }
		public DateTime VremeIzmene { get; set; }
		public string? VrstaIzmene { get; set; }     // KREIRANJE, IZMENA, AKTIVIRAN, DEAKTIVIRAN
		public string? Opis { get; set; }
		public string? Korisnik { get; set; }
	}

	// Veza kupca i racuna (tabela LoyaltyRacuni) - salje je kasa kada se skenira kupac i kada se promeni
	// iznos racuna. API kupca uvek pronalazi po kodu.
	// Brisanje = true (nije kolona): kasir je uklonio kupca sa racuna - red se brise.
	public class LoyaltyRacun
	{
		public int Prodavnica { get; set; }
		public int Kasa { get; set; }
		public int Broj { get; set; }
		public int KupacId { get; set; }
		public string? LoyaltyKod { get; set; }
		public string? LoyaltyNivo { get; set; }
		public decimal? LoyaltyPopust { get; set; }
		public DateTime? Datum { get; set; }           // datum izrade racuna (odredjuje obracunski period)
		public int Transakcija { get; set; } = 1;      // 1 = prodaja, 2 = refundacija
		public decimal Iznos { get; set; }
		public int Tokeni { get; set; }
		public int? Kasir { get; set; }                // sifra kasira
		public bool Brisanje { get; set; }
	}

	// Loyalty podaci koje kasa jos nije preuzela (i potvrda preuzimanja - ista struktura).
	// Periodi i Nivoi se salju svi (cela tabela) kada se Verzija razlikuje od potvrdjene; inace su prazni.
	public class LoyaltyPodaciZaKasu
	{
		public string? Verzija { get; set; }                        // verzija perioda i nivoa (null = nema izmena)
		public List<LoyaltyPeriod> Periodi { get; set; } = new();
		public List<LoyaltyNivo> Nivoi { get; set; } = new();       // svi redovi LoyaltyNivoi (sve verzije)
		public List<LoyaltyKupac> Kupci { get; set; } = new();
		public List<LoyaltyRacun> Racuni { get; set; } = new();     // racuni tekuceg perioda, sa svih kasa
		public List<LoyaltyRacun> Obrisani { get; set; } = new();   // racuni koje je kasa preuzela, a kupac je u medjuvremenu uklonjen (samo kljuc)
	}

	// Odgovor na snimanje kupca - uz status vraca ID i kod (vazno za novog kupca)
	public class LoyaltyKupacResponse : Response
	{
		public int KupacId { get; set; }
		public string? LoyaltyKod { get; set; }
	}
}
