using System.Security.Claims;

namespace Fox_Web_Shop_App_Blazor.Services
{
	public static class KorisnikClaims
	{
		/// <summary>Uloga administratora (ime i lozinka iz Aplikacija:Administrator): vidi sve prodavnice.</summary>
		public const string UlogaAdministrator = "Administrator";

		/// <summary>Šifra koju administrator dobija u kolačiću; nijedan vlasnik je nema (šifre vlasnika su pozitivne).</summary>
		public const int AdministratorId = -1;

		/// <summary>Šifra prijavljenog vlasnika iz kolačića za prijavu (ClaimTypes.NameIdentifier).</summary>
		public static int? KorisnikId(this ClaimsPrincipal user)
			=> int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

		public static bool JeAdministrator(this ClaimsPrincipal user) => user.IsInRole(UlogaAdministrator);
	}
}
