using Fox_API_MP.Models;
using Fox_API_MP.Utils;
using Microsoft.AspNetCore.Mvc;

namespace Fox_API_MP.Controllers
{
	// Endpointi za aplikaciju za telefon FOX_Loyalty_Android (spisak: FOX_Loyalty_Android\API_ENDPOINTI.md).
	// Putanje: {adresa servera}/api/lojalnost/...
	// Greske se vracaju kao HTTP 4xx/5xx sa telom { "poruka": "tekst koji kupac vidi" }.
	// Endpointi sa podacima kupca traze zaglavlje Authorization: Bearer {token}; 401 = token ne vazi.
	[Route("api/lojalnost")]
	[ApiController]
	public class LoyaltyController : ControllerBase
	{
		private readonly LoyaltyAppServis servis;
		private readonly LoyaltySinhronizacijaCentrala sinhronizacija;
		private readonly IConfiguration config;

		public LoyaltyController(LoyaltyAppServis servis, LoyaltySinhronizacijaCentrala sinhronizacija, IConfiguration config)
		{
			this.servis = servis;
			this.sinhronizacija = sinhronizacija;
			this.config = config;
		}

		private IActionResult Odgovor<T>(LoyaltyRezultat<T> r)
		{
			if (r.Uspeh) return Ok(r.Podaci);
			return StatusCode(r.Status, new { poruka = r.Poruka });
		}

		private string? IpAdresa() => HttpContext.Connection.RemoteIpAddress?.ToString();

		private static IActionResult Neovlascen() =>
			new ObjectResult(new { poruka = "Prijava više ne važi. Prijavite se ponovo." }) { StatusCode = 401 };

		// Kupac iz zaglavlja Authorization: Bearer {token}; null = token ne vazi
		private async Task<LoyaltyAppKorisnik?> PrijavljenAsync()
		{
			string zaglavlje = Request.Headers.Authorization.ToString();
			if (!zaglavlje.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return null;
			return await servis.AutorizacijaAsync(zaglavlje.Substring(7).Trim());
		}

		// ===== Registracija i prijava (bez tokena) =====

		[HttpGet("prodavnica/{sifra}")]
		public async Task<IActionResult> Prodavnica(int sifra) => Odgovor(await servis.DajProdavnicuAsync(sifra));

		[HttpGet("saglasnost/{prodavnica}")]
		public async Task<IActionResult> Saglasnost(int prodavnica) => Odgovor(await servis.DajSaglasnostAsync(prodavnica));

		[HttpPost("registracija")]
		public async Task<IActionResult> Registracija([FromBody] LoyaltyAppRegistracija model) =>
			Odgovor(await servis.RegistracijaAsync(model, IpAdresa()));

		[HttpPost("prijava")]
		public async Task<IActionResult> Prijava([FromBody] LoyaltyAppPrijava model) =>
			Odgovor(await servis.PrijavaAsync(model, IpAdresa()));

		[HttpPost("ponovi-kod")]
		public async Task<IActionResult> PonoviKod([FromBody] LoyaltyAppPotvrda model) =>
			Odgovor(await servis.PonoviKodAsync(model?.ZahtevId));

		[HttpPost("verifikacija")]
		public async Task<IActionResult> Verifikacija([FromBody] LoyaltyAppPotvrda model) =>
			Odgovor(await servis.VerifikacijaAsync(model));

		// ===== Podaci kupca (sa tokenom) =====

		[HttpGet("moj-nalog")]
		public async Task<IActionResult> MojNalog()
		{
			var k = await PrijavljenAsync();
			return k == null ? Neovlascen() : Odgovor(await servis.MojNalogAsync(k));
		}

		[HttpGet("kupovine")]
		public async Task<IActionResult> Kupovine()
		{
			var k = await PrijavljenAsync();
			return k == null ? Neovlascen() : Odgovor(await servis.KupovineAsync(k));
		}

		[HttpGet("novosti")]
		public async Task<IActionResult> Novosti()
		{
			var k = await PrijavljenAsync();
			return k == null ? Neovlascen() : Odgovor(await servis.NovostiAsync(k));
		}

		[HttpGet("uputstva")]
		public async Task<IActionResult> Uputstva()
		{
			var k = await PrijavljenAsync();
			return k == null ? Neovlascen() : Odgovor(await servis.UputstvaAsync(k));
		}

		[HttpGet("moja-saglasnost")]
		public async Task<IActionResult> MojaSaglasnost()
		{
			var k = await PrijavljenAsync();
			return k == null ? Neovlascen() : Odgovor(await servis.MojaSaglasnostAsync(k));
		}

		[HttpPost("saglasnost/prihvati")]
		public async Task<IActionResult> PrihvatiSaglasnost([FromBody] LoyaltyAppPrihvati model)
		{
			var k = await PrijavljenAsync();
			return k == null ? Neovlascen() : Odgovor(await servis.PrihvatiSaglasnostAsync(k, model));
		}

		[HttpPost("odjava")]
		public async Task<IActionResult> Odjava()
		{
			var k = await PrijavljenAsync();
			if (k == null) return Neovlascen();
			await servis.OdjavaAsync(k);
			return NoContent();
		}

		// ===== Uskladjivanje sa API-jem prodavnice (LoyaltySinhronizacijaServis u Fox_API_MP_Local) =====
		// Zaglavlje X-Fox-Kljuc mora da odgovara Lojalnost:KljucSinhronizacije iz appsettings.json
		// (isti kljuc je u appsettings.json API-ja prodavnice). {nazivbaze} = baza prodavnice na centrali (S_...).

		private bool DozvoljenaSinhronizacija()
		{
			string kljuc = config["Lojalnost:KljucSinhronizacije"] ?? "";
			if (kljuc == "") return true;
			return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
				System.Text.Encoding.UTF8.GetBytes(Request.Headers["X-Fox-Kljuc"].ToString()),
				System.Text.Encoding.UTF8.GetBytes(kljuc));
		}

		private IActionResult NemaBaze(string nazivbaze) =>
			NotFound(new LoyaltySinhOdgovor { Status = "Error", Message = $"Baza {nazivbaze} nije u sifarniku prodavnica ili nema loyalty tabele (skript 11)." });

		[HttpPost("sinhronizacija/{nazivbaze}/paket")]
		public async Task<IActionResult> SinhronizacijaPaket(string nazivbaze, [FromBody] LoyaltySinhPaket paket)
		{
			if (!DozvoljenaSinhronizacija()) return Unauthorized();
			string? kon = await sinhronizacija.KonekcijaAsync(nazivbaze);
			if (kon == null) return NemaBaze(nazivbaze);
			return Ok(await sinhronizacija.PrimiAsync(kon, paket));
		}

		[HttpGet("sinhronizacija/{nazivbaze}/kupci")]
		public async Task<IActionResult> SinhronizacijaKupci(string nazivbaze)
		{
			if (!DozvoljenaSinhronizacija()) return Unauthorized();
			string? kon = await sinhronizacija.KonekcijaAsync(nazivbaze);
			if (kon == null) return NemaBaze(nazivbaze);
			return Ok(await sinhronizacija.DajKupceZaProdavnicuAsync(kon));
		}

		[HttpPost("sinhronizacija/{nazivbaze}/kupci/potvrda")]
		public async Task<IActionResult> SinhronizacijaPotvrda(string nazivbaze, [FromBody] List<LoyaltySinhPotvrda> potvrde)
		{
			if (!DozvoljenaSinhronizacija()) return Unauthorized();
			string? kon = await sinhronizacija.KonekcijaAsync(nazivbaze);
			if (kon == null) return NemaBaze(nazivbaze);
			int broj = await sinhronizacija.PotvrdiKupceAsync(kon, potvrde);
			return Ok(new LoyaltySinhOdgovor { Status = "OK", Upisano = broj });
		}
	}
}
