using ClosedXML.Excel;
using Fox_API_MP_Local.Models;

namespace Fox_API_MP_Local.Utils
{
	public class ExcelFile
	{
		public  byte[] KreirajExcel(List<PrometZaKnjigovodju> prometi)
		{
			using var workbook = new XLWorkbook();

			var ws = workbook.Worksheets.Add("Promet");

			// Zaglavlje
			ws.Cell(1, 1).Value = "Datum";
			ws.Cell(1, 2).Value = "Kasa";
			ws.Cell(1, 3).Value = "Sifra";
			ws.Cell(1, 4).Value = "BarCod";
			ws.Cell(1, 5).Value = "Naziv";
			ws.Cell(1, 6).Value = "Kolicina";
			ws.Cell(1, 7).Value = "ProdajnaCena";

			// Stil zaglavlja
			var header = ws.Range(1, 1, 1, 7);
			header.Style.Font.Bold = true;

			int red = 2;

			foreach (var p in prometi)
			{
				ws.Cell(red, 1).Value = p.Datum;
				ws.Cell(red, 1).Style.DateFormat.Format = "dd.MM.yyyy";

				ws.Cell(red, 2).Value = p.Kasa;
				ws.Cell(red, 3).Value = p.Sifra;
				ws.Cell(red, 4).Value = p.BarCod ?? "";
				ws.Cell(red, 5).Value = p.Naziv ?? "";
				ws.Cell(red, 6).Value = p.Kolicina;
				ws.Cell(red, 7).Value = p.ProdajnaCena;

				red++;
			}

			// Automatska širina kolona
			ws.Columns().AdjustToContents();

			using var stream = new MemoryStream();
			workbook.SaveAs(stream);

			return stream.ToArray();
		}

		public string KreirajFajl(List<PrometZaKnjigovodju> lista)
		{
			var excel = KreirajExcel(lista);

			string tempFolder = Path.GetTempPath();
			string fileName = $"Promet_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
			string filePath = Path.Combine(Path.GetTempPath(), fileName);

			//System.IO.File.WriteAllBytes(
			//	@"C:\Export\Promet.xlsx",
			//	excel);

			File.WriteAllBytes(filePath, excel);

			return filePath;
		}
	}
}
