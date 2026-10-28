using Microsoft.Data.SqlClient;
using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace Fox_Web_Shop_App_Blazor.Services
{
	/// <summary>Rezultat upita za prikaz u tabeli (kolone nisu unapred poznate).</summary>
	public class TabelaRezultat
	{
		public List<string> Kolone { get; } = new();
		public List<object?[]> Redovi { get; } = new();
		public bool Skraceno { get; set; }
	}

	/// <summary>
	/// AI pitanja: model (OllamaService) pravi SQL, a ovaj servis ga proverava i izvršava nad bazom izabrane prodavnice.
	/// SQL dolazi od modela, pa mu se ne veruje:
	///  - dozvoljen je samo jedan SELECT (bez INTO), bez pristupa drugim bazama/serverima, sys šemi i OPENROWSET-u;
	///  - upit se uvek izvršava u transakciji koja se poništava (ROLLBACK), pa ništa ne može da se upiše;
	///  - čita se najviše Asistent:MaksRedova redova.
	/// Preporuka: ConnectionStrings:AsistentCitanje sa SQL nalogom koji ima samo db_datareader na bazama prodavnica.
	/// </summary>
	public class AsistentService
	{
		private readonly ProdajaService _prodaja;
		private readonly string _konekcija;
		private readonly int _maksRedova;

		private static readonly HashSet<string> ZabranjeneFunkcije = new(StringComparer.OrdinalIgnoreCase)
		{
			"LOGINPROPERTY", "PWDENCRYPT", "PWDCOMPARE", "OPENROWSET", "OPENDATASOURCE", "OPENQUERY"
		};

		public AsistentService(ProdajaService prodaja, IConfiguration configuration)
		{
			_prodaja = prodaja;
			_konekcija = configuration.GetConnectionString("AsistentCitanje") ?? configuration.GetConnectionString("ChainShop")!;
			_maksRedova = configuration.GetValue("Asistent:MaksRedova", 1000);
		}

		/// <summary>Vraća razlog zašto upit nije dozvoljen, ili null ako je u redu.</summary>
		public static string? ProveriUpit(string sql)
		{
			if (string.IsNullOrWhiteSpace(sql))
				return "AI nije vratio SQL upit.";

			var parser = new TSql160Parser(initialQuotedIdentifiers: true);
			var stablo = parser.Parse(new StringReader(sql), out var greske);
			if (greske.Count > 0)
				return "SQL upit nije ispravan: " + greske[0].Message;

			var naredbe = (stablo as TSqlScript)?.Batches.SelectMany(b => b.Statements).ToList() ?? new();
			if (naredbe.Count != 1 || naredbe[0] is not SelectStatement select)
				return "Dozvoljen je samo jedan SELECT upit.";
			if (select.Into is not null)
				return "SELECT INTO nije dozvoljen.";

			var provera = new ProveraUpita();
			select.Accept(provera);
			return provera.Greska;
		}

		public async Task<TabelaRezultat> IzvrsiAsync(int korisnikId, int sifraProdavnice, string sql, CancellationToken ct = default)
		{
			var greska = ProveriUpit(sql);
			if (greska is not null)
				throw new InvalidOperationException(greska);

			var prodavnica = await _prodaja.ProdavnicaVlasnikaAsync(korisnikId, sifraProdavnice)
				?? throw new UnauthorizedAccessException("Prodavnica ne postoji ili ne pripada prijavljenom korisniku.");
			if (string.IsNullOrWhiteSpace(prodavnica.NazivBaze))
				throw new InvalidOperationException("Prodavnica nema podešen naziv baze.");

			var csb = new SqlConnectionStringBuilder(_konekcija) { InitialCatalog = prodavnica.NazivBaze };
			await using var konekcija = new SqlConnection(csb.ConnectionString);
			await konekcija.OpenAsync(ct);

			await using var transakcija = (SqlTransaction)await konekcija.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, ct);
			try
			{
				await using var cmd = new SqlCommand(sql, konekcija, transakcija) { CommandTimeout = 60 };
				await using var citac = await cmd.ExecuteReaderAsync(ct);

				var rezultat = new TabelaRezultat();
				for (var i = 0; i < citac.FieldCount; i++)
					rezultat.Kolone.Add(string.IsNullOrEmpty(citac.GetName(i)) ? $"Kolona {i + 1}" : citac.GetName(i));

				while (await citac.ReadAsync(ct))
				{
					if (rezultat.Redovi.Count == _maksRedova)
					{
						rezultat.Skraceno = true;
						break;
					}

					var red = new object?[citac.FieldCount];
					for (var i = 0; i < citac.FieldCount; i++)
						red[i] = citac.IsDBNull(i) ? null : citac.GetValue(i);
					rezultat.Redovi.Add(red);
				}

				return rezultat;
			}
			finally
			{
				// Upit samo čita; poništavanjem transakcije se odbacuje svaka eventualna izmena.
				await transakcija.RollbackAsync(CancellationToken.None);
			}
		}

		/// <summary>Obilazi ceo upit (i podupite) i odbija pristup van baze prodavnice.</summary>
		private sealed class ProveraUpita : TSqlFragmentVisitor
		{
			public string? Greska { get; private set; }

			private void Odbij(string razlog) => Greska ??= razlog;

			public override void Visit(SchemaObjectName node)
			{
				if (node.ServerIdentifier is not null || node.DatabaseIdentifier is not null)
					Odbij("Upit sme da čita samo bazu izabrane prodavnice.");
				else if (string.Equals(node.SchemaIdentifier?.Value, "sys", StringComparison.OrdinalIgnoreCase))
					Odbij("Sistemski pogledi (sys) nisu dozvoljeni.");
			}

			public override void Visit(FunctionCall node)
			{
				if (ZabranjeneFunkcije.Contains(node.FunctionName.Value))
					Odbij($"Funkcija {node.FunctionName.Value} nije dozvoljena.");

				if (node.CallTarget is MultiPartIdentifierCallTarget cilj)
				{
					var delovi = cilj.MultiPartIdentifier.Identifiers;
					if (delovi.Count > 1 || string.Equals(delovi[0].Value, "sys", StringComparison.OrdinalIgnoreCase))
						Odbij("Upit sme da koristi samo funkcije iz baze izabrane prodavnice.");
				}
			}

			public override void Visit(OpenRowsetTableReference node) => Odbij("OPENROWSET nije dozvoljen.");
			public override void Visit(BulkOpenRowset node) => Odbij("OPENROWSET nije dozvoljen.");
			public override void Visit(OpenQueryTableReference node) => Odbij("OPENQUERY nije dozvoljen.");
			public override void Visit(AdHocTableReference node) => Odbij("OPENDATASOURCE nije dozvoljen.");
		}
	}
}
