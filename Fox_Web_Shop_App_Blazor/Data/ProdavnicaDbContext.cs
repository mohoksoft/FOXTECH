using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Fox_Web_Shop_App_Blazor.Data
{
	/// <summary>
	/// Baza jedne prodavnice (FiskalniRacun, FiskalniRacunStavke, FiskalniRacunVrstePlacanja...).
	/// Upiti se izvršavaju preko Database.SqlQuery, pa kontekst nema mapirane entitete.
	/// </summary>
	public class ProdavnicaDbContext : DbContext
	{
		public ProdavnicaDbContext(DbContextOptions<ProdavnicaDbContext> options) : base(options) { }
	}

	/// <summary>
	/// Pravi ProdavnicaDbContext za zadatu bazu. Konekcioni string se izvodi iz "ChainShop"
	/// (isti server i kredencijali), menja se samo naziv baze. Pooling ostaje uključen.
	/// </summary>
	public class ProdavnicaDbFactory
	{
		private readonly string _osnovnaKonekcija;

		public ProdavnicaDbFactory(IConfiguration configuration)
		{
			_osnovnaKonekcija = configuration.GetConnectionString("ChainShop")
				?? throw new InvalidOperationException("Nedostaje ConnectionStrings:ChainShop u konfiguraciji.");
		}

		public ProdavnicaDbContext Kreiraj(string nazivBaze)
		{
			if (string.IsNullOrWhiteSpace(nazivBaze))
				throw new ArgumentException("Prodavnica nema podešen naziv baze.", nameof(nazivBaze));

			// SqlConnectionStringBuilder pravilno escape-uje vrednost, nema ručnog spajanja stringova.
			var csb = new SqlConnectionStringBuilder(_osnovnaKonekcija) { InitialCatalog = nazivBaze };

			var options = new DbContextOptionsBuilder<ProdavnicaDbContext>()
				.UseSqlServer(csb.ConnectionString)
				.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
				.Options;

			return new ProdavnicaDbContext(options);
		}
	}
}
