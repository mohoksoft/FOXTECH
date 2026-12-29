using System.Globalization;

namespace Fox_Web_Shop_App_Blazor.Services
{
	public enum VrstaUgradjenog { UkupnaProdaja, Racuni, TrenutniPromet, Pocetna, Lokacije }

	/// <summary>
	/// Poziv ugrađenog izveštaja koji AI vraća umesto SQL-a: "IZVESTAJ: naziv; period; svi|fiskalizovani".
	/// Izvršava ga ProdajaService, pa je rezultat isti kao na stranici Izveštaj. U istom obliku se čuva i u AiIzvestaji.Upit;
	/// period (npr. "danas") se računa pri svakom pokretanju. Datume računa aplikacija, a ne model.
	/// </summary>
	public sealed record UgradjeniIzvestaj(VrstaUgradjenog Vrsta, string Period, bool SamoFiskalizovani)
	{
		public const string Prefiks = "IZVESTAJ:";

		public static bool JePoziv(string? tekst) => tekst?.TrimStart().StartsWith(Prefiks, StringComparison.OrdinalIgnoreCase) == true;

		/// <summary>Čita poziv; ako nije ispravan vraća null i razlog (koji ide i modelu na ispravku).</summary>
		public static UgradjeniIzvestaj? Procitaj(string tekst, out string razlog)
		{
			razlog = "";
			var delovi = tekst.Trim()[Prefiks.Length..].Split(';', StringSplitOptions.TrimEntries);

			if (delovi[0].Length == 0 || char.IsDigit(delovi[0][0]) || !Enum.TryParse<VrstaUgradjenog>(delovi[0], true, out var vrsta) || !Enum.IsDefined(vrsta))
			{
				razlog = Jezik.T("Nepoznat ugrađeni izveštaj: {0}.", delovi[0]);
				return null;
			}

			var period = delovi.Length > 1 ? delovi[1] : "";
			if (Datumi(period, DateTime.Today) is null)
			{
				razlog = Jezik.T("Period izveštaja nije ispravan: {0}.", period);
				return null;
			}

			var racuni = delovi.Length > 2 ? delovi[2].ToLowerInvariant() : "svi";
			// Početna i Lokacije nemaju filter "Fiskalizovano", pa se takav zahtev ne sme prećutno zanemariti.
			if (delovi.Length > 3 || racuni is not ("svi" or "fiskalizovani")
				|| (racuni == "fiskalizovani" && vrsta is (VrstaUgradjenog.Pocetna or VrstaUgradjenog.Lokacije)))
			{
				razlog = Jezik.T("Izveštaj {0} ne podržava filter: {1}.", vrsta, string.Join("; ", delovi.Skip(2)));
				return null;
			}

			return new UgradjeniIzvestaj(vrsta, period, racuni == "fiskalizovani");
		}

		// Osnove naziva meseci (pokrivaju i padeže: oktobar, oktobru, oktobra); model ponekad vrati naziv umesto yyyy-MM.
		private static readonly string[] Meseci =
			["januar", "februar", "mart", "april", "maj", "jun", "jul", "avgust", "septemb", "oktob", "novemb", "decemb"];

		/// <summary>
		/// Prvi i poslednji dan perioda (oba uključena), ili null ako period nije prepoznat. Podržano: danas, juce,
		/// ova_sedmica, prosla_sedmica, ovaj_mesec, prosli_mesec, ova_godina, prosla_godina, poslednjih_N_dana,
		/// naziv meseca (tekuća godina), yyyy, yyyy-MM, yyyy-MM-dd i raspon od..do.
		/// </summary>
		public static (DateTime Od, DateTime Do)? Datumi(string period, DateTime danas)
		{
			var granice = period.Split("..", StringSplitOptions.TrimEntries);
			if (granice.Length == 2)
			{
				var raspon = (Od: Jedan(granice[0], danas)?.Od, Do: Jedan(granice[1], danas)?.Do);
				return raspon is { Od: { } od, Do: { } dO } && od <= dO ? (od, dO) : null;
			}
			return granice.Length == 1 ? Jedan(granice[0], danas) : null;
		}

		private static (DateTime Od, DateTime Do)? Jedan(string period, DateTime danas)
		{
			danas = danas.Date;
			var ponedeljak = danas.AddDays(-(((int)danas.DayOfWeek + 6) % 7));
			var mesec = new DateTime(danas.Year, danas.Month, 1);
			period = period.ToLowerInvariant();

			switch (period)
			{
				case "danas": return (danas, danas);
				case "juce" or "juče": return (danas.AddDays(-1), danas.AddDays(-1));
				case "ova_sedmica": return (ponedeljak, ponedeljak.AddDays(6));
				case "prosla_sedmica": return (ponedeljak.AddDays(-7), ponedeljak.AddDays(-1));
				case "ovaj_mesec": return CeoMesec(mesec);
				case "prosli_mesec": return CeoMesec(mesec.AddMonths(-1));
				case "ova_godina": return CelaGodina(danas.Year);
				case "prosla_godina": return CelaGodina(danas.Year - 1);
			}

			var brojMeseca = Array.FindIndex(Meseci, m => period.StartsWith(m)) + 1;
			if (brojMeseca > 0 && period.Length <= 10 && period.All(char.IsLetter))
				return CeoMesec(new DateTime(danas.Year, brojMeseca, 1));

			var delovi = period.Split('_');
			if (delovi is ["poslednjih", var broj, "dana"]
				&& int.TryParse(broj, NumberStyles.None, CultureInfo.InvariantCulture, out var dana) && dana is > 0 and <= 3660)
				return (danas.AddDays(1 - dana), danas);

			if (Datum(period, "yyyy-MM-dd") is { } dan) return (dan, dan);
			if (Datum(period, "yyyy-MM") is { } prvi) return CeoMesec(prvi);
			if (Datum(period, "yyyy") is { } godina) return CelaGodina(godina.Year);
			return null;
		}

		private static DateTime? Datum(string tekst, string format)
			=> DateTime.TryParseExact(tekst, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) && d.Year is >= 2000 and < 2100 ? d : null;

		private static (DateTime, DateTime) CeoMesec(DateTime prvi) => (prvi, prvi.AddMonths(1).AddDays(-1));
		private static (DateTime, DateTime) CelaGodina(int godina) => (new DateTime(godina, 1, 1), new DateTime(godina, 12, 31));
	}
}
