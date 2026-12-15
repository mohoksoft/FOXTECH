namespace Fox_API_MP_Local.Models
{
	// Reklamna strana (tabela LoyaltyPromo) - strana "Novosti" u aplikaciji za telefon.
	// Slika je JPEG smanjen na najvise 800 px sirine (smanjuje je Prodavnica pre slanja).
	public class LoyaltyPromo
	{
		public int Id { get; set; }                  // 0 = nova reklama
		public int Prodavnica { get; set; }
		public string? Naslov { get; set; }
		public string? Opis { get; set; }
		public byte[]? Slika { get; set; }           // pri izmeni null = slika se ne menja
		public string? SlikaTip { get; set; }
		public int? Sirina { get; set; }
		public int? Visina { get; set; }
		public int Redosled { get; set; }
		public DateTime? VaziOd { get; set; }        // null = odmah
		public DateTime? VaziDo { get; set; }        // null = bez kraja
		public bool Aktivan { get; set; } = true;
		public string? Korisnik { get; set; }
		public DateTime? VremeUnosa { get; set; }
		public DateTime? VremeIzmene { get; set; }

		// PRIKAZUJE_SE, SAKRIVENA, CEKA (VaziOd u buducnosti), ISTEKLA (VaziDo prosao)
		public string Status
		{
			get
			{
				DateTime danas = DateTime.Today;
				if (!Aktivan) return "SAKRIVENA";
				if (VaziDo.HasValue && VaziDo.Value.Date < danas) return "ISTEKLA";
				if (VaziOd.HasValue && VaziOd.Value.Date > danas) return "CEKA";
				return "PRIKAZUJE_SE";
			}
		}
	}

	// Odeljak uputstava (tabela LoyaltyUputstva) - strana "Uputstva" u aplikaciji
	public class LoyaltyUputstvo
	{
		public int Id { get; set; }
		public int Prodavnica { get; set; }
		public string? Naslov { get; set; }
		public string? Tekst { get; set; }
		public int Redosled { get; set; }
		public bool Aktivan { get; set; } = true;
		public string? Korisnik { get; set; }
		public DateTime? VremeUnosa { get; set; }
		public DateTime? VremeIzmene { get; set; }
	}

	// Verzija teksta saglasnosti (tabela LoyaltySaglasnosti)
	public class LoyaltySaglasnost
	{
		public int Id { get; set; }
		public int Prodavnica { get; set; }
		public string? Verzija { get; set; }
		public string? Naslov { get; set; }
		public string? Tekst { get; set; }
		public DateTime VaziOd { get; set; }
		public string? Korisnik { get; set; }
		public DateTime? VremeUnosa { get; set; }
		public DateTime? VremeIzmene { get; set; }

		public int BrojKupaca { get; set; }          // koliko kupaca je pristalo na ovu verziju (ne cuva se)
		public string? Status { get; set; }          // VAZECA, BUDUCA, RANIJA (racuna API)
	}
}
