namespace Fox_API_MP_Local.Models
{
	public class KarticaPopust
	{
		public int Id { get; set; }
		public string? BarCode { get; set; }
		public decimal Iznos { get; set; }
		public decimal PoeniPrekoIznosa { get; set; }
		public decimal PoenNaSvakiIznos { get; set; }
		public string? Telefon {  get; set; }
		public bool Aktivna { get; set; }

	}
}
