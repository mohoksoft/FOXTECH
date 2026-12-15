using Fox_API_MP_Local.Models;
using Fox_API_MP_Local.Utils;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;

namespace Fox_API_MP_Local.Controllers
{
	// Statisticki izvestaji za Prodavnicu (ekran Promet). Isti prefiks kao MPLocalController.
	[Route("MPLocal/api")]
	[ApiController]
	public class IzvestajiController : ControllerBase
	{
		// GET izvestaj/{prodavnica}/{vrsta}/{od}/{do}?fisk=1   (datumi yyyy-MM-dd, ukljucivo)
		[HttpGet]
		[Route("izvestaj/{prodavnica}/{vrsta}/{od}/{do}")]
		public Izvestaj DajIzvestaj(int prodavnica, string vrsta, string od, string @do, [FromQuery] int fisk = 0)
		{
			if (!DateTime.TryParseExact(od, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime datumOd) ||
				!DateTime.TryParseExact(@do, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime datumDo))
				return new Izvestaj { Vrsta = vrsta, Poruka = "Neispravan datum." };

			IzvestajiServis servis = new IzvestajiServis(Globals.DajKonekcijuZaGlavnuBazu());
			return servis.Daj(vrsta, prodavnica, datumOd, datumDo, fisk == 1);
		}

		// GET bekapduplikati/{prodavnica}/{od}/{do}   (datumi yyyy-MM-dd, ukljucivo, po vremenu upisa u log)
		// Stavke iz FRStavkeBekapLog koje su bekapovane vise puta (ista sifra, kasa, rbr i broj).
		[HttpGet]
		[Route("bekapduplikati/{prodavnica}/{od}/{do}")]
		public FRStavkeBekapDuplikatiIzvestaj DajDuplikateBekapaStavki(int prodavnica, string od, string @do)
		{
			if (!DateTime.TryParseExact(od, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime datumOd) ||
				!DateTime.TryParseExact(@do, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime datumDo))
				return new FRStavkeBekapDuplikatiIzvestaj { Od = od, Do = @do, Poruka = "Neispravan datum." };

			IzvestajiServis servis = new IzvestajiServis(Globals.DajKonekcijuZaGlavnuBazu());
			return servis.DajDuplikateBekapaStavki(prodavnica, datumOd, datumDo);
		}

		// Tabela sa ekrana Prodavnice -> .xlsx
		[HttpPost]
		[Route("izvestajexcel")]
		public IActionResult IzvestajExcel([FromBody] IzvestajExcelZahtev zahtev)
		{
			byte[] fajl = IzvestajiServis.NapraviExcel(zahtev);
			return File(fajl, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Izvestaj.xlsx");
		}
	}
}
