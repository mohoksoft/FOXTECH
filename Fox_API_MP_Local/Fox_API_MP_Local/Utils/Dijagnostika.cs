using Fox_API_MP_Local.Models;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Data.SqlClient;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Tracing;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace Fox_API_MP_Local.Utils
{
	// Dijagnostika za problem "posle nekog vremena API-ju ne moze da se pristupi preko mreze".
	// Sve pise u logs\dijagnostika_yyyyMMdd.log (cuva se 30 dana). Belezi:
	//  - pokretanje i gasenje servisa (i da li je prethodni put nasilno prekinut)
	//  - neuhvacene greske, sve SQL greske (i one koje DBTools proguta u catch), upozorenja i greske samog ASP.NET-a
	//  - spore, zaglavljene i neuspele zahteve
	//  - svakog minuta proverava: niti, SQL konekciju, port, IP adrese i mrezni profil; svakih 5 minuta upisuje red STANJE
	// Provera ide na posebnoj niti, pa radi i kada su sve niti servisa zauzete.
	public static class Dijagnostika
	{
		private const int IntervalSekundi = 60;
		private const int StanjeNaMinuta = 5;
		private const int SporZahtevMs = 5000;
		private const int ZaglavljenZahtevMs = 30000;
		private const int BezMrezeMinuta = 10;
		private const int CuvajDana = 30;
		private const int NajviseStalnihVeza = 7;   // IIS na Windows 10/11 obradjuje najvise 10 zahteva istovremeno, a stalna veza zauzima mesto

		private static readonly string logDir = Path.Combine(AppContext.BaseDirectory, "logs");
		private static readonly string radiFajl = Path.Combine(logDir, "dijagnostika_radi.txt");
		private static readonly object bravaFajl = new();

		// ===== upis u log =====

		public static void Upisi(string nivo, string poruka)
		{
			try
			{
				lock (bravaFajl)
				{
					Directory.CreateDirectory(logDir);
					File.AppendAllText(Path.Combine(logDir, $"dijagnostika_{DateTime.Now:yyyyMMdd}.log"),
						$"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{nivo}] {poruka}{Environment.NewLine}", Encoding.UTF8);
				}
			}
			catch { }   // log nikad ne sme da obori servis
		}

		private static readonly Dictionary<string, (DateTime Vreme, int Preskoceno)> poslednjiUpisi = new();

		// Ista pojava (kljuc) upisuje se najvise jednom u zadatom periodu, uz broj preskocenih ponavljanja
		public static void UpisiProredjeno(string kljuc, string nivo, string poruka, int sekundi = 60)
		{
			lock (poslednjiUpisi)
			{
				var sada = DateTime.UtcNow;
				if (poslednjiUpisi.TryGetValue(kljuc, out var p))
				{
					if ((sada - p.Vreme).TotalSeconds < sekundi)
					{
						poslednjiUpisi[kljuc] = (p.Vreme, p.Preskoceno + 1);
						return;
					}
					if (p.Preskoceno > 0) poruka += $" (u medjuvremenu ponovljeno jos {p.Preskoceno} puta)";
				}
				else if (poslednjiUpisi.Count > 1000) poslednjiUpisi.Clear();
				poslednjiUpisi[kljuc] = (sada, 0);
			}
			Upisi(nivo, poruka);
		}

		// Samo pocetak putanje ("/MPLocal/api/loginkasa"): ostatak moze da sadrzi lozinke i podatke kupaca
		public static string SkratiPutanju(string? putanja)
		{
			var delovi = (putanja ?? "").Split('?')[0].Split('/', StringSplitOptions.RemoveEmptyEntries);
			return "/" + string.Join("/", delovi.Take(3)) + (delovi.Length > 3 ? "/..." : "");
		}

		public static string SkratiUrl(string? url) =>
			Uri.TryCreate(url, UriKind.Absolute, out var u) ? u.Authority + SkratiPutanju(u.AbsolutePath) : "neispravna adresa";

		// ===== pokretanje =====

		private static WebApplication? aplikacija;
		private static SqlBrojaci? sqlBrojaci;

		public static void Pokreni(WebApplication app)
		{
			aplikacija = app;
			using (var p = Process.GetCurrentProcess())
				Upisi("START", $"API Local {Globals.TekucaVerzijaAplikacije} se pokrece; proces {p.ProcessName} (PID {p.Id}), racunar {Environment.MachineName}, korisnik {Environment.UserName}, folder {AppContext.BaseDirectory}");
			ProveriPrethodniRad();

			AppDomain.CurrentDomain.UnhandledException += (_, e) => Upisi("FATALNO", "Neuhvacena greska, proces se gasi: " + e.ExceptionObject);
			AppDomain.CurrentDomain.ProcessExit += (_, _) => { Upisi("STOP", "Proces se gasi. " + Stanje()); ObrisiRadiFajl(); };
			AppDomain.CurrentDomain.FirstChanceException += (_, e) => SvakaGreska(e.Exception);
			TaskScheduler.UnobservedTaskException += (_, e) =>
				UpisiProredjeno("unobserved" + e.Exception.InnerException?.GetType(), "GRESKA", "Greska u pozadinskom zadatku koju niko nije obradio: " + e.Exception);

			app.Lifetime.ApplicationStarted.Register(() => Upisi("START", "Servis je pokrenut i prima zahteve. Adrese: " + string.Join(", ", Adrese())));
			app.Lifetime.ApplicationStopping.Register(() => Upisi("STOP", "Zatrazeno je gasenje servisa (IIS recycle / idle timeout / rucno / greska pozadinskog servisa). " + Stanje()));
			app.Lifetime.ApplicationStopped.Register(() => { Upisi("STOP", "Servis je zaustavljen."); ObrisiRadiFajl(); });

			NetworkChange.NetworkAddressChanged += (_, _) => ProveriMrezu();
			NetworkChange.NetworkAvailabilityChanged += (_, e) => Upisi("MREZA", e.IsAvailable ? "Mreza je ponovo dostupna." : "MREZA NIJE DOSTUPNA (kabl / wifi / adapter).");

			try { sqlBrojaci = new SqlBrojaci(); } catch (Exception ex) { Upisi("UPOZORENJE", "SQL brojaci nisu dostupni: " + ex.Message); }

			app.Use(PratiZahtev);
			new Thread(Nadzor) { IsBackground = true, Name = "Dijagnostika", Priority = ThreadPriority.AboveNormal }.Start();
		}

		// Fajl postoji samo dok servis radi. Ako je ostao od ranije, prethodni proces nije uredno ugasen.
		private static void ProveriPrethodniRad()
		{
			try
			{
				if (File.Exists(radiFajl))
				{
					var d = File.ReadAllText(radiFajl).Split('|');
					bool josRadi = false;
					try { using var p = Process.GetProcessById(int.Parse(d[0])); using var ja = Process.GetCurrentProcess(); josRadi = p.Id != ja.Id && p.ProcessName == ja.ProcessName; }
					catch { }
					Upisi("UPOZORENJE", josRadi
						? $"Prethodni proces (PID {d[0]}) jos radi - IIS recycle sa preklapanjem ili dve kopije servisa."
						: $"PRETHODNI RAD JE NASILNO PREKINUT (pad procesa, ubijen proces ili nestanak struje). PID {d[0]}, poslednji put ziv u {d[1]}. Pogledati Event Viewer oko tog vremena.");
				}
			}
			catch (Exception ex) { Upisi("UPOZORENJE", "Provera prethodnog rada: " + ex.Message); }
			UpisiRadiFajl();
		}

		private static void UpisiRadiFajl()
		{
			try { Directory.CreateDirectory(logDir); File.WriteAllText(radiFajl, $"{Environment.ProcessId}|{DateTime.Now:yyyy-MM-dd HH:mm:ss}"); }
			catch { }
		}

		private static void ObrisiRadiFajl()
		{
			// kod preklapanja fajl mozda vec pripada novom procesu
			try { if (File.ReadAllText(radiFajl).StartsWith(Environment.ProcessId + "|")) File.Delete(radiFajl); }
			catch { }
		}

		// ===== greske =====

		[ThreadStatic] private static bool uObradi;

		// Poziva se za svaku gresku u trenutku nastanka, i kada je kod posle uhvati i precuti
		private static void SvakaGreska(Exception ex)
		{
			if (uObradi) return;
			bool pul = ex is InvalidOperationException && ex.Message.Contains("pool", StringComparison.OrdinalIgnoreCase);
			if (!pul && ex is not SqlException && ex is not OutOfMemoryException) return;

			uObradi = true;
			try
			{
				string mesto = "nepoznato";
				foreach (var f in new StackTrace(false).GetFrames())
				{
					var m = f.GetMethod();
					if (m?.DeclaringType is not { } t || t.FullName?.StartsWith("Fox_API_MP_Local") != true || t.FullName.Contains(nameof(Dijagnostika))) continue;
					mesto = t.FullName.Replace("Fox_API_MP_Local.", "") + "." + m.Name;
					break;
				}
				string broj = ex is SqlException s ? $" (SQL greska {s.Number})" : "";
				UpisiProredjeno($"greska|{ex.GetType().Name}|{broj}|{mesto}", pul ? "ALARM" : "GRESKA",
					(pul ? "NEMA SLOBODNIH SQL KONEKCIJA (neka metoda ih ne zatvara): " : "") + $"{mesto}{broj}: {ex.Message} {OpisSql()}");
			}
			catch { }
			finally { uObradi = false; }
		}

		// ===== zahtevi =====

		private sealed record Zahtev(string Opis, string Klijent, long Pocetak, bool Dugotrajan);

		private static readonly ConcurrentDictionary<long, Zahtev> aktivni = new();
		private static readonly ConcurrentDictionary<string, DateTime> klijenti = new();
		private static long brojZahteva;
		private static long poslednjiSaMreze;      // DateTime.Ticks, 0 = jos nije bilo
		private static int portIzZahteva;

		private static async Task PratiZahtev(HttpContext ctx, RequestDelegate dalje)
		{
			long id = Interlocked.Increment(ref brojZahteva);
			var adresa = ctx.Connection.RemoteIpAddress;
			if (adresa?.IsIPv4MappedToIPv6 == true) adresa = adresa.MapToIPv4();
			var lokalna = ctx.Connection.LocalIpAddress;
			if (lokalna?.IsIPv4MappedToIPv6 == true) lokalna = lokalna.MapToIPv4();
			string klijent = adresa?.ToString() ?? "?";

			if (ctx.Connection.LocalPort > 0) portIzZahteva = ctx.Connection.LocalPort;
			if (adresa != null && !IPAddress.IsLoopback(adresa) && !adresa.Equals(lokalna))
			{
				if (klijenti.Count > 200) klijenti.Clear();
				if (klijenti.TryAdd(klijent, DateTime.Now)) Upisi("INFO", "Prvi zahtev sa adrese " + klijent);
				klijenti[klijent] = DateTime.Now;
				Interlocked.Exchange(ref poslednjiSaMreze, DateTime.Now.Ticks);
			}

			// WebSocket i SignalR veze normalno traju satima
			bool dugotrajan = ctx.Request.Headers.Upgrade.ToString().Contains("websocket", StringComparison.OrdinalIgnoreCase)
				|| ctx.Request.Path.StartsWithSegments("/syncHub");
			string opis = ctx.Request.Method + " " + SkratiPutanju(ctx.Request.Path.Value);
			long pocetak = Stopwatch.GetTimestamp();
			aktivni[id] = new Zahtev(opis, klijent, pocetak, dugotrajan);
			try
			{
				await dalje(ctx);
				int status = ctx.Response.StatusCode;
				if (status >= 500 || status is 307 or 308)
					UpisiProredjeno($"status|{status}|{opis}", status >= 500 ? "GRESKA" : "UPOZORENJE",
						$"{opis} od {klijent}: HTTP {status}{(status < 500 ? " (preusmeravanje na https)" : "")}");
			}
			catch (Exception ex)
			{
				if (ctx.RequestAborted.IsCancellationRequested)
					UpisiProredjeno("prekid|" + opis, "UPOZORENJE", $"{opis}: klijent {klijent} je prekinuo vezu posle {Proteklo(pocetak)} ms ({ex.GetType().Name})");
				else
					UpisiProredjeno($"zahtev|{ex.GetType().Name}|{opis}", "GRESKA", $"{opis} od {klijent}: {ex}");
				throw;
			}
			finally
			{
				aktivni.TryRemove(id, out _);
				long ms = Proteklo(pocetak);
				if (!dugotrajan && ms > SporZahtevMs)
					UpisiProredjeno("spor|" + opis, "SPORO", $"{opis} od {klijent} trajao {ms} ms. {Stanje()}");
			}
		}

		private static long Proteklo(long pocetak) => (long)Stopwatch.GetElapsedTime(pocetak).TotalMilliseconds;

		// ===== nadzor =====

		private static void Nadzor()
		{
			uObradi = true;   // greske same provere se ne belezi dva puta
			int krug = 0;
			bool bezMreze = false;
			DateTime poslednjeBrisanje = DateTime.MinValue;
			while (true)
			{
				try
				{
					UpisiRadiFajl();
					ProveriNiti();
					ProveriZahteve();
					ProveriStalneVeze();
					ProveriSql();
					ProveriMrezu();
					ProveriPort();

					long t = Interlocked.Read(ref poslednjiSaMreze);
					if (t > 0)
					{
						bool nema = (DateTime.Now - new DateTime(t)).TotalMinutes >= BezMrezeMinuta;
						if (nema && !bezMreze) Upisi("UPOZORENJE", $"Nema nijednog novog zahteva sa mreze od {new DateTime(t):HH:mm:ss} (normalno van radnog vremena). {Stanje()}");
						if (!nema && bezMreze) Upisi("INFO", "Zahtevi sa mreze ponovo stizu.");
						bezMreze = nema;
					}

					if (krug % StanjeNaMinuta == 0) Upisi("STANJE", Stanje());
					if (poslednjeBrisanje.Date != DateTime.Today) { ObrisiStareLogove(); poslednjeBrisanje = DateTime.Today; }
				}
				catch (Exception ex) { UpisiProredjeno("nadzor", "GRESKA", "Nadzor: " + ex, 600); }

				krug++;
				var pre = DateTime.UtcNow;
				Thread.Sleep(IntervalSekundi * 1000);
				double trajalo = (DateTime.UtcNow - pre).TotalSeconds;
				if (trajalo > IntervalSekundi + 15)
					Upisi("ALARM", $"Servis je stajao {trajalo - IntervalSekundi:F0} s (racunar u sleep/hibernate rezimu, zamrznut proces ili pomeren sat).");
			}
		}

		private static int nitiCekaju;

		private static void ProveriNiti()
		{
			// prethodna proba jos ceka: ne gomilaju se nove
			if (Volatile.Read(ref nitiCekaju) == 1) { Upisi("ALARM", "SVE NITI SERVISA SU I DALJE ZAUZETE, novi zahtevi stoje u redu. " + Stanje()); return; }
			Volatile.Write(ref nitiCekaju, 1);
			long pocetak = Stopwatch.GetTimestamp();
			var gotovo = new ManualResetEventSlim();
			ThreadPool.QueueUserWorkItem(_ => { Volatile.Write(ref nitiCekaju, 0); gotovo.Set(); });
			if (!gotovo.Wait(5000)) Upisi("ALARM", "SVE NITI SERVISA SU ZAUZETE duze od 5 s, servis ne moze da odgovara. " + Stanje());
			else if (Proteklo(pocetak) > 1000) Upisi("UPOZORENJE", $"Servis kasni sa obradom, slobodna nit cekana {Proteklo(pocetak)} ms. {Stanje()}");
		}

		private static void ProveriZahteve()
		{
			var zaglavljeni = aktivni.Values.Where(z => !z.Dugotrajan && Proteklo(z.Pocetak) > ZaglavljenZahtevMs).OrderBy(z => z.Pocetak).ToList();
			if (zaglavljeni.Count > 0)
				Upisi("ALARM", $"ZAGLAVLJENI ZAHTEVI ({zaglavljeni.Count}): " + string.Join("; ", zaglavljeni.Take(10).Select(z => $"{z.Opis} od {z.Klijent} traje {Proteklo(z.Pocetak) / 1000} s")));
		}

		private static void ProveriStalneVeze()
		{
			var stalne = aktivni.Values.Where(z => z.Dugotrajan).OrderBy(z => z.Pocetak).ToList();
			if (stalne.Count >= NajviseStalnihVeza)
				UpisiProredjeno("stalneveze", "ALARM", $"PREVISE STALNIH VEZA: {stalne.Count} (kod 10 IIS na Windows 10/11 prestaje da prima zahteve). "
					+ string.Join("; ", stalne.Take(20).Select(z => $"{z.Klijent} traje {Proteklo(z.Pocetak) / 60000} min")), 600);
		}

		private static bool sqlGreska;

		private static void ProveriSql()
		{
			string konekcija = Globals.DajKonekcijuZaGlavnuBazu();
			long pocetak = Stopwatch.GetTimestamp();
			try
			{
				ProbajSql(konekcija);
				long ms = Proteklo(pocetak);
				if (sqlGreska) Upisi("INFO", "SQL konekcija ponovo radi.");
				else if (ms > 2000) Upisi("UPOZORENJE", $"SQL konekcija spora: {ms} ms. {OpisSql()}");
				sqlGreska = false;
			}
			catch (Exception ex)
			{
				sqlGreska = true;
				// proba mimo pula razdvaja "SQL server ne radi" od "servis je potrosio svoje konekcije"
				string zakljucak;
				try
				{
					ProbajSql(new SqlConnectionStringBuilder(konekcija) { Pooling = false, ConnectTimeout = 5 }.ConnectionString);
					zakljucak = "SQL server RADI, ali je servis potrosio svoje konekcije";
				}
				catch (Exception ex2) { zakljucak = "SQL server ne odgovara ni van pula: " + ex2.Message; }
				UpisiProredjeno("sql", "ALARM", $"SQL PROVERA NIJE USPELA posle {Proteklo(pocetak)} ms: {ex.Message} | {zakljucak}. {OpisSql()}", 240);
			}
		}

		private static void ProbajSql(string konekcija)
		{
			using var con = new SqlConnection(konekcija);
			con.Open();
			using var cmd = new SqlCommand("SELECT 1", con) { CommandTimeout = 5 };
			cmd.ExecuteScalar();
		}

		private static readonly object bravaMreza = new();
		private static string? poslednjaMreza;

		private static void ProveriMrezu()
		{
			try
			{
				lock (bravaMreza)
				{
					string m = OpisMreze();
					if (m == poslednjaMreza) return;
					Upisi("MREZA", poslednjaMreza == null ? m : $"PROMENA MREZE: {m} (ranije: {poslednjaMreza})");
					poslednjaMreza = m;
				}
			}
			catch (Exception ex) { UpisiProredjeno("mreza", "UPOZORENJE", "Provera mreze: " + ex.Message, 3600); }
		}

		private static List<IPAddress> LokalneAdrese() => NetworkInterface.GetAllNetworkInterfaces()
			.Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
			.SelectMany(n => n.GetIPProperties().UnicastAddresses).Select(a => a.Address)
			.Where(a => a.AddressFamily == AddressFamily.InterNetwork).OrderBy(a => a.ToString()).ToList();

		private static string OpisMreze()
		{
			var ip = LokalneAdrese();
			return "IP adrese: " + (ip.Count == 0 ? "NEMA" : string.Join(", ", ip)) + "; mrezni profil: " + MrezniProfil();
		}

		// Kada Windows prebaci mrezu na profil "Public", firewall obicno blokira pristup sa drugih racunara
		private static string MrezniProfil()
		{
			if (!OperatingSystem.IsWindows()) return "-";
			try
			{
				dynamic nlm = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("DCB00C01-570F-4A9B-8D69-199FDBA5723B"))!)!;
				var mreze = new List<string>();
				foreach (dynamic n in nlm.GetNetworks(1))   // 1 = povezane mreze
				{
					int k = (int)n.GetCategory();
					mreze.Add($"{n.GetName()} = {(k == 0 ? "PUBLIC (firewall moze da blokira pristup)" : k == 1 ? "Private" : "Domain")}");
				}
				mreze.Sort();
				return mreze.Count == 0 ? "nema povezanih mreza" : string.Join(", ", mreze);
			}
			catch (Exception ex) { return "nije moguce procitati (" + ex.GetType().Name + ")"; }
		}

		private static IEnumerable<string> Adrese()
		{
			try { return aplikacija?.Services.GetService<IServer>()?.Features.Get<IServerAddressesFeature>()?.Addresses.ToArray() ?? Array.Empty<string>(); }
			catch { return Array.Empty<string>(); }
		}

		// Samo TCP veza, bez HTTP zahteva: HTTP zahtev bi drzao IIS budnim i sakrio eventualni idle timeout
		private static void ProveriPort()
		{
			int port = 0;
			foreach (var a in Adrese())
			{
				var m = System.Text.RegularExpressions.Regex.Match(a, @"^http://.*:(\d+)");
				if (m.Success) { port = int.Parse(m.Groups[1].Value); break; }
			}
			if (port == 0) port = portIzZahteva;
			if (port == 0) return;

			foreach (var ip in LokalneAdrese().Prepend(IPAddress.Loopback))
			{
				string greska = "";
				try
				{
					using var s = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
					var r = s.BeginConnect(ip, port, null, null);
					if (!r.AsyncWaitHandle.WaitOne(3000)) greska = "nema odgovora 3 s";
					else s.EndConnect(r);
				}
				catch (Exception ex) { greska = ex.Message; }
				if (greska != "")
					UpisiProredjeno("port|" + ip, "ALARM", $"Port {port} na adresi {ip} NE PRIHVATA VEZE: {greska}", 600);
			}
		}

		private static void ObrisiStareLogove()
		{
			foreach (var f in Directory.GetFiles(logDir, "dijagnostika_*.log"))
				if (File.GetLastWriteTime(f) < DateTime.Now.AddDays(-CuvajDana)) File.Delete(f);
		}

		// ===== opis stanja =====

		public static string Stanje()
		{
			try
			{
				using var p = Process.GetCurrentProcess();
				ThreadPool.GetAvailableThreads(out int slobodne, out _);
				ThreadPool.GetMaxThreads(out int najvise, out _);
				var a = aktivni.Values.ToList();
				var kl = klijenti.OrderByDescending(k => k.Value).Take(10).Select(k => $"{k.Key} u {k.Value:HH:mm:ss}");
				var sb = new StringBuilder();
				sb.Append($"radi {(DateTime.Now - p.StartTime).TotalHours:F1} h; memorija {p.WorkingSet64 / 1048576} MB; handle {p.HandleCount}; niti procesa {p.Threads.Count}");
				sb.Append($"; niti pula zauzeto {najvise - slobodne} od {ThreadPool.ThreadCount}, na cekanju {ThreadPool.PendingWorkItemCount}");
				sb.Append($"; zahteva ukupno {Interlocked.Read(ref brojZahteva)}, u obradi {a.Count(z => !z.Dugotrajan)}, stalnih veza {a.Count(z => z.Dugotrajan)}");
				sb.Append("; " + OpisSql());
				sb.Append("; poslednji zahtev po klijentu: " + (klijenti.IsEmpty ? "nema" : string.Join(", ", kl)));
				return sb.ToString();
			}
			catch (Exception ex) { return "stanje nije dostupno: " + ex.Message; }
		}

		private static string OpisSql() => sqlBrojaci == null ? "" : sqlBrojaci.Opis();

		// Brojaci konekcija iz Microsoft.Data.SqlClient. Ako broj zauzetih stalno raste, neka metoda ne zatvara konekciju (granica je 100).
		private sealed class SqlBrojaci : EventListener
		{
			// static: OnEventSourceCreated se poziva iz konstruktora osnovne klase
			private static readonly ConcurrentDictionary<string, double> vrednosti = new();

			protected override void OnEventSourceCreated(EventSource izvor)
			{
				if (izvor.Name == "Microsoft.Data.SqlClient.EventSource")
					EnableEvents(izvor, EventLevel.Informational, EventKeywords.None, new Dictionary<string, string?> { ["EventCounterIntervalSec"] = "10" });
			}

			protected override void OnEventWritten(EventWrittenEventArgs e)
			{
				if (e.EventName != "EventCounters" || e.Payload == null) return;
				foreach (var d in e.Payload.OfType<IDictionary<string, object>>())
				{
					if (!d.TryGetValue("Name", out var ime)) continue;
					if (d.TryGetValue("Mean", out var v)) vrednosti[ime.ToString()!] = Convert.ToDouble(v);
					// brojaci tipa Increment daju samo prirastaj od proslog puta, pa se sabiraju
					else if (d.TryGetValue("Increment", out var i)) vrednosti.AddOrUpdate(ime.ToString()!, Convert.ToDouble(i), (_, staro) => staro + Convert.ToDouble(i));
				}
			}

			public string Opis()
			{
				string V(string ime) => vrednosti.TryGetValue(ime, out var v) ? v.ToString("F0") : "?";
				return $"SQL konekcije: zauzeto {V("number-of-active-connections")}, slobodno {V("number-of-free-connections")}, nezatvorene pokupio GC {V("number-of-reclaimed-connections")}";
			}
		}
	}

	// Upozorenja i greske iz ILogger-a (ASP.NET, IIS, pozadinski servisi). Pod IIS-om se konzola ne vidi, pa su se do sada gubile.
	public sealed class DijagnostikaLoggerProvider : ILoggerProvider
	{
		public ILogger CreateLogger(string kategorija) => new Pisac(kategorija);
		public void Dispose() { }

		private sealed class Pisac(string kategorija) : ILogger
		{
			public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
			public bool IsEnabled(LogLevel nivo) => nivo >= LogLevel.Warning && nivo != LogLevel.None;

			public void Log<TState>(LogLevel nivo, EventId id, TState state, Exception? ex, Func<TState, Exception?, string> format)
			{
				if (!IsEnabled(nivo)) return;
				string poruka = format(state, ex);
				Dijagnostika.UpisiProredjeno($"ilogger|{kategorija}|{id.Id}|{ex?.GetType().Name}|{(poruka.Length > 60 ? poruka[..60] : poruka)}",
					nivo == LogLevel.Warning ? "UPOZORENJE" : nivo == LogLevel.Critical ? "FATALNO" : "GRESKA",
					$"{kategorija}: {poruka}{(ex == null ? "" : Environment.NewLine + ex)}");
			}
		}
	}
}
