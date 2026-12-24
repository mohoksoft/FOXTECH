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

		// Tabele i funkcije koje model sme da čita (one iz Prompts/FoxSql-sistem.txt). Ostale (npr. Loyalty* sa podacima kupaca) su zabranjene.
		private static readonly HashSet<string> DozvoljeniObjekti = new(StringComparer.OrdinalIgnoreCase)
		{
			"FiskalniRacun", "FiskalniRacunStavke", "FiskalniRacunVrstePlacanja",
			"SifarnikVrstaPlacanja", "SifarnikVrstaRacuna", "SifarnikTransakcija", "SifarnikKasira", "SifarnikArtikli",
			"Lager", "Nalepnica", "PregledPrometaUPeriodu"
		};

		// Kolone koje se nikad ne čitaju, ni preko SELECT * (SifarnikKasira.Lozinka).
		private static readonly HashSet<string> ZabranjeneKolone = new(StringComparer.OrdinalIgnoreCase) { "Lozinka" };
		private const string TabelaSaLozinkom = "SifarnikKasira";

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
				return Jezik.T("AI nije vratio SQL upit.");

			var parser = new TSql160Parser(initialQuotedIdentifiers: true);
			var stablo = parser.Parse(new StringReader(sql), out var greske);
			if (greske.Count > 0)
				return Jezik.T("SQL upit nije ispravan: ") + greske[0].Message;

			var naredbe = (stablo as TSqlScript)?.Batches.SelectMany(b => b.Statements).ToList() ?? new();
			if (naredbe.Count != 1 || naredbe[0] is not SelectStatement select)
				return Jezik.T("Dozvoljen je samo jedan SELECT upit.");
			if (select.Into is not null)
				return Jezik.T("{0} nije dozvoljen.", "SELECT INTO");

			// Nazivi CTE-ova (WITH x AS ...) se u FROM pojavljuju kao tabele, pa se skupljaju pre provere.
			var cte = new NaziviCte();
			select.Accept(cte);

			var provera = new ProveraUpita(cte.Nazivi);
			select.Accept(provera);
			if (provera.Greska is null && provera.CitaTabeluSaLozinkom && provera.ImaZvezdicu)
				return Jezik.T("Iz tabele {0} se ne sme čitati SELECT *; navedi kolone.", TabelaSaLozinkom);
			return provera.Greska;
		}

		/// <summary>
		/// Neto prodaja: model uz kolonu za refundacije (CASE WHEN frs.Iznos &lt; 0 ...) ponekad ostavi i uobičajeni
		/// uslov frs.Iznos &gt; 0 u WHERE (prepisuje ga iz primera), pa su refundacije uvek 0, a neto jednak prodaji.
		/// Tada se taj uslov uklanja iz WHERE. Ostali upiti se vraćaju neizmenjeni.
		/// </summary>
		public static string IspraviNetoProdaju(string sql)
		{
			if (string.IsNullOrWhiteSpace(sql))
				return sql;

			var parser = new TSql160Parser(initialQuotedIdentifiers: true);
			var stablo = parser.Parse(new StringReader(sql), out var greske);
			if (greske.Count > 0)
				return sql;

			var neto = new NetoProdaja(sql);
			stablo.Accept(neto);
			if (neto.Zamena is not { } z)
				return sql;
			return string.Concat(sql.AsSpan(0, z.Pocetak), z.Tekst, sql.AsSpan(z.Pocetak + z.Duzina));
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
					rezultat.Kolone.Add(string.IsNullOrEmpty(citac.GetName(i)) ? Jezik.T("Kolona {0}", i + 1) : citac.GetName(i));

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

		/// <summary>
		/// Traži SELECT koji u kolonama ima uslov X.Iznos &lt; 0 (refundacije), a u WHERE (među uslovima spojenim sa AND)
		/// X.Iznos &gt; 0 za istu kolonu. Zamena izbacuje taj uslov zajedno sa njegovim AND. Menja se samo prvi takav SELECT.
		/// </summary>
		private sealed class NetoProdaja(string sql) : TSqlFragmentVisitor
		{
			public (int Pocetak, int Duzina, string Tekst)? Zamena { get; private set; }

			public override void Visit(QuerySpecification node)
			{
				if (Zamena is not null || node.WhereClause?.SearchCondition is not { } uslov)
					return;

				var refundacije = new KoloneRefundacija();
				foreach (var kolona in node.SelectElements)
					kolona.Accept(refundacije);
				if (refundacije.Kolone.Count == 0)
					return;

				if (JeUslovPozitivnog(uslov, refundacije.Kolone))
					Zamena = (node.WhereClause.StartOffset, node.WhereClause.FragmentLength, "");
				else
					Ukloni(uslov, refundacije.Kolone);
			}

			// AND je levo asocijativan: ((a AND b) AND c) AND d, pa se ide niz levu granu.
			private void Ukloni(BooleanExpression izraz, HashSet<string> kolone)
			{
				while (izraz is BooleanBinaryExpression { BinaryExpressionType: BooleanBinaryExpressionType.And } i)
				{
					if (JeUslovPozitivnog(i.SecondExpression, kolone))
					{
						Zamena = (i.StartOffset, i.FragmentLength, Tekst(i.FirstExpression));
						return;
					}
					if (JeUslovPozitivnog(i.FirstExpression, kolone))
					{
						Zamena = (i.StartOffset, i.FragmentLength, Tekst(i.SecondExpression));
						return;
					}
					izraz = i.FirstExpression;
				}
			}

			private string Tekst(TSqlFragment f) => sql.Substring(f.StartOffset, f.FragmentLength);

			private static bool JeUslovPozitivnog(BooleanExpression izraz, HashSet<string> kolone)
				=> izraz is BooleanComparisonExpression { ComparisonType: BooleanComparisonType.GreaterThan } p
					&& JeNula(p.SecondExpression)
					&& NazivIznosa(p.FirstExpression) is { } naziv && kolone.Contains(naziv);

			internal static bool JeNula(ScalarExpression e)
				=> e is Literal { LiteralType: LiteralType.Integer or LiteralType.Numeric } l
					&& decimal.TryParse(l.Value, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var v)
					&& v == 0;

			// Pun naziv kolone Iznos (npr. "frs.Iznos"), ili null ako izraz nije kolona Iznos.
			internal static string? NazivIznosa(ScalarExpression e)
				=> e is ColumnReferenceExpression { MultiPartIdentifier.Identifiers: { Count: > 0 } delovi }
					&& string.Equals(delovi[^1].Value, "Iznos", StringComparison.OrdinalIgnoreCase)
					? string.Join(".", delovi.Select(d => d.Value)).ToLowerInvariant()
					: null;
		}

		/// <summary>Kolone Iznos koje se u izrazima porede sa &lt; 0 ili &lt;= 0 (refundacije).</summary>
		private sealed class KoloneRefundacija : TSqlFragmentVisitor
		{
			public HashSet<string> Kolone { get; } = new();

			public override void Visit(BooleanComparisonExpression node)
			{
				if (node.ComparisonType is BooleanComparisonType.LessThan or BooleanComparisonType.LessThanOrEqualTo
					&& NetoProdaja.JeNula(node.SecondExpression)
					&& NetoProdaja.NazivIznosa(node.FirstExpression) is { } naziv)
					Kolone.Add(naziv);
			}
		}

		/// <summary>Obilazi ceo upit (i podupite) i odbija pristup van baze prodavnice.</summary>
		private sealed class NaziviCte : TSqlFragmentVisitor
		{
			public HashSet<string> Nazivi { get; } = new(StringComparer.OrdinalIgnoreCase);

			public override void Visit(CommonTableExpression node) => Nazivi.Add(node.ExpressionName.Value);
		}

		private sealed class ProveraUpita(HashSet<string> naziviCte) : TSqlFragmentVisitor
		{
			public string? Greska { get; private set; }
			public bool CitaTabeluSaLozinkom { get; private set; }
			public bool ImaZvezdicu { get; private set; }

			private void Odbij(string razlog) => Greska ??= razlog;

			public override void Visit(SchemaObjectName node)
			{
				if (node.ServerIdentifier is not null || node.DatabaseIdentifier is not null)
					Odbij(Jezik.T("Upit sme da čita samo bazu izabrane prodavnice."));
				else if (string.Equals(node.SchemaIdentifier?.Value, "sys", StringComparison.OrdinalIgnoreCase))
					Odbij(Jezik.T("Sistemski pogledi (sys) nisu dozvoljeni."));
			}

			// Tabela u FROM/JOIN i funkcija koja vraća tabelu (dbo.PregledPrometaUPeriodu(...)) moraju biti na spisku.
			public override void Visit(NamedTableReference node) => ProveriObjekat(node.SchemaObject);
			public override void Visit(SchemaObjectFunctionTableReference node) => ProveriObjekat(node.SchemaObject);

			private void ProveriObjekat(SchemaObjectName ime)
			{
				var naziv = ime.BaseIdentifier?.Value ?? "";
				var sema = ime.SchemaIdentifier?.Value;

				if (sema is null && naziviCte.Contains(naziv))
					return;
				if ((sema is not null && !string.Equals(sema, "dbo", StringComparison.OrdinalIgnoreCase)) || !DozvoljeniObjekti.Contains(naziv))
					Odbij(Jezik.T("Tabela {0} nije dozvoljena.", naziv));
				if (string.Equals(naziv, TabelaSaLozinkom, StringComparison.OrdinalIgnoreCase))
					CitaTabeluSaLozinkom = true;
			}

			// SELECT * i SELECT k.* (COUNT(*) nije SelectStarExpression).
			public override void Visit(SelectStarExpression node) => ImaZvezdicu = true;

			public override void Visit(ColumnReferenceExpression node)
			{
				var kolona = node.MultiPartIdentifier?.Identifiers.LastOrDefault()?.Value;
				if (kolona is not null && ZabranjeneKolone.Contains(kolona))
					Odbij(Jezik.T("Kolona {0} nije dozvoljena.", kolona));
			}

			public override void Visit(FunctionCall node)
			{
				if (ZabranjeneFunkcije.Contains(node.FunctionName.Value))
					Odbij(Jezik.T("Funkcija {0} nije dozvoljena.", node.FunctionName.Value));

				if (node.CallTarget is MultiPartIdentifierCallTarget cilj)
				{
					var delovi = cilj.MultiPartIdentifier.Identifiers;
					if (delovi.Count > 1 || string.Equals(delovi[0].Value, "sys", StringComparison.OrdinalIgnoreCase))
						Odbij(Jezik.T("Upit sme da koristi samo funkcije iz baze izabrane prodavnice."));
				}
			}

			public override void Visit(OpenRowsetTableReference node) => Odbij(Jezik.T("{0} nije dozvoljen.", "OPENROWSET"));
			public override void Visit(BulkOpenRowset node) => Odbij(Jezik.T("{0} nije dozvoljen.", "OPENROWSET"));
			public override void Visit(OpenQueryTableReference node) => Odbij(Jezik.T("{0} nije dozvoljen.", "OPENQUERY"));
			public override void Visit(AdHocTableReference node) => Odbij(Jezik.T("{0} nije dozvoljen.", "OPENDATASOURCE"));
		}
	}
}
