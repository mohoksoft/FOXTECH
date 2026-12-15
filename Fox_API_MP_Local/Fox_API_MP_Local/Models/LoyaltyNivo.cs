namespace Fox_API_MP_Local.Models
{
	// Zapis iz tabele LoyaltyNivoi - jedan nivo (SILVER / GOLD / PLATINUM) za jedan obracunski period,
	// u jednoj verziji pravila. Verzija = svi nivoi perioda sa istim VaziOd.
	// Redovi se ne menjaju; nova pravila se dodaju kao nova verzija.
	public class LoyaltyNivo
	{
		public int Id { get; set; }
		public int Prodavnica { get; set; }
		public int PeriodId { get; set; }
		public int Redosled { get; set; }
		public string? Naziv { get; set; }
		public int PragTokena { get; set; }
		public decimal Popust { get; set; }
		public DateTime? VaziOd { get; set; }
		public bool Aktivan { get; set; } = true;
		public string? Korisnik { get; set; }
		public DateTime? VremeUnosa { get; set; }
	}

	// Zapis iz tabele LoyaltyPeriodi - obracunski period prodavnice, sa vazecim nivoima
	public class LoyaltyPeriod
	{
		public int Id { get; set; }                 // 0 = novi period
		public int Prodavnica { get; set; }
		public DateTime DatumOd { get; set; }
		public DateTime DatumDo { get; set; }
		public string? Korisnik { get; set; }
		public DateTime? VremeUnosa { get; set; }
		public DateTime? VremeIzmene { get; set; }
		public List<LoyaltyNivo> Nivoi { get; set; } = new List<LoyaltyNivo>();

		// ZAVRSEN / TEKUCI / BUDUCI (u odnosu na danasnji dan)
		public string Status
		{
			get
			{
				DateTime danas = DateTime.Today;
				if (DatumDo.Date < danas) return "ZAVRSEN";
				if (DatumOd.Date > danas) return "BUDUCI";
				return "TEKUCI";
			}
		}
	}
}
