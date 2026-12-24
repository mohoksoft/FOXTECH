using Fox_Web_Shop_App_Blazor.Models;
using Microsoft.EntityFrameworkCore;

namespace Fox_Web_Shop_App_Blazor.Data
{
	/// <summary>Centralna baza ChainShop: vlasnici, šifarnik prodavnica i sačuvani AI izveštaji.</summary>
	public class ChainShopDbContext : DbContext
	{
		public ChainShopDbContext(DbContextOptions<ChainShopDbContext> options) : base(options) { }

		public DbSet<Korisnik> Korisnici => Set<Korisnik>();
		public DbSet<Prodavnica> Prodavnice => Set<Prodavnica>();
		public DbSet<AiIzvestaj> AiIzvestaji => Set<AiIzvestaj>();
	}
}
