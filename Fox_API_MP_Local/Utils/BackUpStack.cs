using Fox_API_MP_Local.Models;

namespace Fox_API_MP_Local.Utils
{
	public static class BackUpStack
	{
		public static List<FRZaglavlje> FiskalniRacuni { get; set; } = new List<FRZaglavlje>();
		public static List<FRStavka> StavkeRacuna { get; set; } = new List<FRStavka>();
		public static List<Proizvod> Artikli { get; set; } = new List<Proizvod>();
		public static List<FRVrstaPlacanja> FRVrstePlacanja { get; set; } = new List<FRVrstaPlacanja>();
	}

	public class FRZaglavlje
	{
		public bool BackUpOK { get; set; }
		public FiskalniRacun? FiskalniRacun { get; set; }
	}

	public class FRStavka
	{
		public bool BackUpOK { get; set; }
		public FiskalniRacunStavka? FiskalniRacunStavka { get; set; }
	}

	public class Proizvod
	{
		public bool BackUpOK { get; set; }
		public Artikal? Artikal { get; set; }
	}

	public class FRVrstaPlacanja
	{
		public bool BackUpOK { get; set; }
		public int RobnaKuca { get; set; }
		public int Prodavnica { get; set; }
		public int Kasa { get; set; }
		public string? PFR { get; set; }
		public int Broj { get; set; }
		public int VrstaPlacanja { get; set; }
		public double Iznos { get; set; }
		public DateTime? DatumVreme { get; set; }
	}
}
