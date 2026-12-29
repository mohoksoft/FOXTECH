using System.Globalization;
using Microsoft.AspNetCore.Localization;

namespace Fox_Web_Shop_App_Blazor.Services
{
	/// <summary>
	/// Jezik interfejsa (srpski, engleski, kineski). Bira se na stranici za prijavu i čuva u kolačiću
	/// (.AspNetCore.Culture), a UseRequestLocalization ga postavlja kao CurrentUICulture za svaki zahtev i Blazor vezu.
	/// Format datuma i iznosa (CurrentCulture) ostaje iz Aplikacija:Kultura.
	/// Prevodi su ključevani srpskim tekstom: T("Prijava") vraća prevod za izabrani jezik, a srpski tekst ako prevoda nema.
	/// </summary>
	public static class Jezik
	{
		public const string Srpski = "sr-Latn-RS";
		public const string Engleski = "en";
		public const string Kineski = "zh-Hans";

		/// <summary>Kod jezika i naziv na tom jeziku (za izbor na prijavi).</summary>
		public static readonly (string Kod, string Naziv)[] Podrzani =
		[
			(Srpski, "Srpski"),
			(Engleski, "English"),
			(Kineski, "中文")
		];

		public static string Trenutni
		{
			get
			{
				var kultura = CultureInfo.CurrentUICulture;
				if (kultura.TwoLetterISOLanguageName == "zh") return Kineski;
				if (kultura.TwoLetterISOLanguageName == "en") return Engleski;
				return Srpski;
			}
		}

		/// <summary>Vrednost atributa lang na html elementu.</summary>
		public static string HtmlLang => Trenutni switch
		{
			Engleski => "en",
			Kineski => "zh-Hans",
			_ => "sr"
		};

		public static string T(string tekst)
		{
			var jezik = Trenutni;
			if (jezik == Srpski || !Prevodi.TryGetValue(tekst, out var prevod))
				return tekst;
			return (jezik == Kineski ? prevod.Zh : prevod.En) ?? tekst;
		}

		public static string T(string tekst, params object?[] argumenti) => string.Format(T(tekst), argumenti);

		/// <summary>Kolačić sa izabranim jezikom; kultura za format ostaje ista.</summary>
		public static void Sacuvaj(HttpContext context, string kod, CultureInfo kultura)
		{
			if (!Podrzani.Any(j => j.Kod == kod))
				kod = Srpski;

			context.Response.Cookies.Append(
				CookieRequestCultureProvider.DefaultCookieName,
				CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(kultura, new CultureInfo(kod))),
				new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true, SameSite = SameSiteMode.Lax, HttpOnly = true });
		}

		private static readonly Dictionary<string, (string En, string Zh)> Prevodi = new()
		{
			// Zajedničko
			["Jezik"] = ("Language", "语言"),
			["Učitavanje..."] = ("Loading...", "加载中..."),
			["Učitavanje podataka..."] = ("Loading data...", "正在加载数据..."),
			["Nazad"] = ("Back", "返回"),
			["Početna"] = ("Home", "首页"),
			["Da"] = ("Yes", "是"),
			["Ne"] = ("No", "否"),
			["Osveži"] = ("Refresh", "刷新"),
			["Nema podataka za prikaz."] = ("No data to display.", "没有可显示的数据。"),
			["Greška pri učitavanju podataka."] = ("Error loading data.", "加载数据出错。"),
			["Prodavnica ne postoji ili vam nije dostupna."] = ("The store does not exist or is not available to you.", "门店不存在或您无权访问。"),

			// Gornja traka
			["Dashboard"] = ("Dashboard", "控制面板"),
			["Odjava"] = ("Log out", "退出登录"),
			["Došlo je do greške."] = ("An error has occurred.", "发生错误。"),
			["Osveži stranicu"] = ("Reload page", "刷新页面"),

			// Prijava i registracija
			["Prijava"] = ("Sign in", "登录"),
			["Korisničko ime"] = ("Username", "用户名"),
			["Lozinka"] = ("Password", "密码"),
			["Prijavi se"] = ("Sign in", "登录"),
			["Registracija novog korisnika"] = ("Register a new user", "注册新用户"),
			["Prijava trenutno nije moguća: greška pri povezivanju sa bazom."] = ("Sign-in is currently unavailable: database connection error.", "当前无法登录：数据库连接错误。"),
			["Neispravno korisničko ime ili lozinka."] = ("Invalid username or password.", "用户名或密码错误。"),
			["Unesite korisničko ime."] = ("Enter your username.", "请输入用户名。"),
			["Unesite lozinku."] = ("Enter your password.", "请输入密码。"),
			["Registracija"] = ("Registration", "注册"),
			["Registracija novih korisnika nije dozvoljena. Obratite se administratoru."] = ("Registration of new users is not allowed. Please contact the administrator.", "不允许注册新用户。请联系管理员。"),
			["Potvrda lozinke"] = ("Confirm password", "确认密码"),
			["Registruj se"] = ("Register", "注册"),
			["Korisničko ime može imati najviše 50 znakova."] = ("Username can be at most 50 characters long.", "用户名最多 50 个字符。"),
			["Lozinka može imati najviše 50 znakova."] = ("Password can be at most 50 characters long.", "密码最多 50 个字符。"),
			["Lozinke se ne poklapaju."] = ("Passwords do not match.", "两次输入的密码不一致。"),
			["Korisnik već postoji."] = ("User already exists.", "用户已存在。"),
			["Registracija nije uspela."] = ("Registration failed.", "注册失败。"),

			// Dashboard
			["Promena lozinke"] = ("Change password", "修改密码"),
			["Trenutna lozinka"] = ("Current password", "当前密码"),
			["Nova lozinka"] = ("New password", "新密码"),
			["Sačuvaj lozinku"] = ("Save password", "保存密码"),
			["Lozinka je uspešno promenjena."] = ("Password changed successfully.", "密码修改成功。"),
			["Unesite trenutnu lozinku."] = ("Enter your current password.", "请输入当前密码。"),
			["Unesite novu lozinku."] = ("Enter a new password.", "请输入新密码。"),
			["Korisnik nije pronađen."] = ("User not found.", "未找到用户。"),
			["Trenutna lozinka je netačna."] = ("The current password is incorrect.", "当前密码不正确。"),
			["Promena lozinke nije uspela."] = ("Password change failed.", "密码修改失败。"),
			["Nova prodavnica"] = ("New store", "新门店"),
			["Naziv"] = ("Name", "名称"),
			["Mesto"] = ("City", "城市"),
			["Adresa"] = ("Address", "地址"),
			["Dodaj prodavnicu"] = ("Add store", "添加门店"),
			["Unesite naziv."] = ("Enter a name.", "请输入名称。"),
			["Naziv može imati najviše 100 znakova."] = ("Name can be at most 100 characters long.", "名称最多 100 个字符。"),
			["Unesite mesto."] = ("Enter the city.", "请输入城市。"),
			["Unesite adresu."] = ("Enter the address.", "请输入地址。"),
			["Greška pri formiranju prodavnice: "] = ("Error creating the store: ", "创建门店出错："),
			["Prodavnicu može formirati samo vlasnik."] = ("Only an owner can create a store.", "只有店主可以创建门店。"),
			["Naziv prodavnice može sadržati samo slova, brojeve, razmak i znak _."] = ("The store name may only contain letters, digits, spaces and the _ character.", "门店名称只能包含字母、数字、空格和 _ 字符。"),
			["Ne postoji SQL skripta za formiranje baze prodavnice: {0}"] = ("The SQL script for creating the store database does not exist: {0}", "用于创建门店数据库的 SQL 脚本不存在：{0}"),
			["Prodavnica sa tim nazivom već postoji."] = ("A store with that name already exists.", "同名门店已存在。"),
			["Baza {0} već postoji na SQL serveru."] = ("Database {0} already exists on the SQL server.", "数据库 {0} 已存在于 SQL 服务器上。"),
			["Nije moguće napraviti bazu {0} (proverite da SQL nalog ima pravo CREATE DATABASE): {1}"] = ("Unable to create database {0} (check that the SQL account has the CREATE DATABASE permission): {1}", "无法创建数据库 {0}（请确认 SQL 账户具有 CREATE DATABASE 权限）：{1}"),
			["Formiranje objekata u bazi {0} nije uspelo: {1}"] = ("Creating objects in database {0} failed: {1}", "在数据库 {0} 中创建对象失败：{1}"),
			["Prodavnica {0} sa pripadajućim objektima je formirana."] = ("Store {0} and its objects have been created.", "门店 {0} 及其相关对象已创建。"),

			// Pregled prodavnica
			["Pregled prodavnica"] = ("Stores overview", "门店概览"),
			["Nemate nijednu prodavnicu."] = ("You don't have any stores.", "您还没有任何门店。"),
			["Izaberi prodavnicu:"] = ("Select a store:", "选择门店："),
			["-- Izaberi prodavnicu --"] = ("-- Select a store --", "-- 选择门店 --"),

			// Izveštaj
			["Izveštaj"] = ("Report", "报表"),
			["Izveštaj za prodavnicu: {0}"] = ("Report for store: {0}", "门店报表：{0}"),
			["Računi"] = ("Receipts", "收据"),
			["Trenutni promet"] = ("Current sales", "当前营业额"),
			["Lokacije"] = ("Locations", "库位"),
			["AI izveštaji"] = ("AI reports", "AI 报表"),
			["Nabavka"] = ("Purchasing", "采购"),
			["Prodaja"] = ("Sales", "销售"),
			["Datum od"] = ("Date from", "开始日期"),
			["Datum do"] = ("Date to", "结束日期"),
			["Lokacija"] = ("Location", "库位"),
			["Fiskalizovano"] = ("Fiscalized", "已税控"),
			["Nefiskalizovano"] = ("Not fiscalized", "未税控"),
			["Kasa"] = ("Register", "收银机"),
			["Kasir"] = ("Cashier", "收银员"),
			["Broj"] = ("Number", "编号"),
			["Datum"] = ("Date", "日期"),
			["Vreme fiskalizacije"] = ("Fiscalization time", "税控时间"),
			["Vrsta plaćanja"] = ("Payment type", "支付方式"),
			["Transakcija"] = ("Transaction", "交易类型"),
			["Iznos"] = ("Amount", "金额"),
			["Vreme unosa"] = ("Entry time", "录入时间"),
			["Šifra"] = ("Code", "编码"),
			["Količina"] = ("Quantity", "数量"),
			["Cena"] = ("Price", "价格"),
			["Gotovina"] = ("Cash", "现金"),
			["Kartica"] = ("Card", "银行卡"),
			["Čekovi"] = ("Cheques", "支票"),
			["Ostalo"] = ("Other", "其他"),
			["Ukupno za kasu"] = ("Register total", "收银机合计"),
			["Količina ulaz"] = ("Quantity in", "入库数量"),
			["Količina prodaja"] = ("Quantity sold", "销售数量"),
			["Ukupno: {0} RSD"] = ("Total: {0} RSD", "合计：{0} RSD"),
			["\"Datum do\" ne može biti pre \"Datum od\"."] = ("\"Date to\" cannot be before \"Date from\".", "“结束日期”不能早于“开始日期”。"),

			// AI pitanja
			["AI pitanja"] = ("AI questions", "AI 提问"),
			["AI pitanja za prodavnicu: {0}"] = ("AI questions for store: {0}", "门店 AI 提问：{0}"),
			["Pitanje"] = ("Question", "问题"),
			["npr. Daj mi 5 najprodavanijih artikala u avgustu."] = ("e.g. Give me the 5 best-selling items in August.", "例如：列出八月份最畅销的 5 种商品。"),
			["Enter šalje pitanje, Shift+Enter prelazi u novi red."] = ("Enter sends the question, Shift+Enter starts a new line.", "按 Enter 发送问题，按 Shift+Enter 换行。"),
			["Traži"] = ("Search", "搜索"),
			["Sakrij SQL"] = ("Hide SQL", "隐藏 SQL"),
			["Prikaži SQL"] = ("Show SQL", "显示 SQL"),
			["Redova: {0}"] = ("Rows: {0}", "行数：{0}"),
			[" (prikazan je samo početak rezultata)"] = (" (only the beginning of the result is shown)", "（仅显示结果的开头部分）"),
			["AI priprema upit..."] = ("AI is preparing the query...", "AI 正在生成查询..."),
			["AI ispravlja upit ({0}/{1})..."] = ("AI is correcting the query ({0}/{1})...", "AI 正在修正查询（{0}/{1}）..."),
			["Greška u komunikaciji sa AI serverom: "] = ("Error communicating with the AI server: ", "与 AI 服务器通信出错："),
			["AI nije vratio SQL upit. Pokušajte da preformulišete pitanje."] = ("The AI did not return an SQL query. Try rephrasing the question.", "AI 未返回 SQL 查询。请尝试换一种方式提问。"),
			["Greška u SQL upitu: "] = ("Error in the SQL query: ", "SQL 查询出错："),
			["Ukupna prodaja"] = ("Total sales", "销售总额"),
			["Nepoznat ugrađeni izveštaj: {0}."] = ("Unknown built-in report: {0}.", "未知的内置报表：{0}。"),
			["Period izveštaja nije ispravan: {0}."] = ("Invalid report period: {0}.", "报表期间无效：{0}。"),
			["Izveštaj {0} ne podržava filter: {1}."] = ("Report {0} does not support the filter: {1}.", "报表 {0} 不支持筛选：{1}。"),
			["AI nije vratio SQL upit."] = ("The AI did not return an SQL query.", "AI 未返回 SQL 查询。"),
			["SQL upit nije ispravan: "] = ("The SQL query is invalid: ", "SQL 查询无效："),
			["Dozvoljen je samo jedan SELECT upit."] = ("Only a single SELECT query is allowed.", "只允许一个 SELECT 查询。"),
			["{0} nije dozvoljen."] = ("{0} is not allowed.", "不允许使用 {0}。"),
			["Funkcija {0} nije dozvoljena."] = ("Function {0} is not allowed.", "不允许使用函数 {0}。"),
			["Upit sme da čita samo bazu izabrane prodavnice."] = ("The query may only read the selected store's database.", "查询只能读取所选门店的数据库。"),
			["Sistemski pogledi (sys) nisu dozvoljeni."] = ("System views (sys) are not allowed.", "不允许使用系统视图 (sys)。"),
			["Upit sme da koristi samo funkcije iz baze izabrane prodavnice."] = ("The query may only use functions from the selected store's database.", "查询只能使用所选门店数据库中的函数。"),
			["Kolona {0}"] = ("Column {0}", "列 {0}"),
			["Tabela {0} nije dozvoljena."] = ("Table {0} is not allowed.", "不允许使用表 {0}。"),
			["Kolona {0} nije dozvoljena."] = ("Column {0} is not allowed.", "不允许使用列 {0}。"),
			["Iz tabele {0} se ne sme čitati SELECT *; navedi kolone."] = ("SELECT * is not allowed on table {0}; list the columns.", "表 {0} 不允许使用 SELECT *，请列出列名。"),
			["Format odgovora AI servera nije prepoznat."] = ("The AI server response format was not recognized.", "无法识别 AI 服务器的响应格式。"),

			// Sačuvani AI izveštaji
			["Sačuvani izveštaji"] = ("Saved reports", "已保存的报表"),
			["Sačuvani izveštaji trenutno nisu dostupni."] = ("Saved reports are currently unavailable.", "已保存的报表暂时无法使用。"),
			["Sačuvaj"] = ("Save", "保存"),
			["Otkaži"] = ("Cancel", "取消"),
			["Obriši"] = ("Delete", "删除"),
			["Promeni naziv"] = ("Rename", "重命名"),
			["Obrisati izveštaj „{0}“?"] = ("Delete report \"{0}\"?", "删除报表“{0}”？"),
			["Izveštaj: {0}"] = ("Report: {0}", "报表：{0}"),
			["Sačuvaj izveštaj"] = ("Save report", "保存报表"),
			["Naziv izveštaja"] = ("Report name", "报表名称"),
			["Izveštaj je sačuvan."] = ("The report has been saved.", "报表已保存。"),
			["Izveštaj nije sačuvan."] = ("The report was not saved.", "报表未保存。"),
			["Naziv nije promenjen."] = ("The name was not changed.", "名称未更改。"),
			["Izveštaj nije obrisan."] = ("The report was not deleted.", "报表未删除。"),
			["Napravi ponovo preko AI"] = ("Recreate with AI", "用 AI 重新生成"),
			["Sačuvani upit više ne radi; AI će napraviti novi iz istog pitanja i sačuvati ga u izveštaj."] = ("The saved query no longer works; the AI will create a new one from the same question and save it to the report.", "已保存的查询已失效；AI 将根据同一问题生成新查询并保存到报表中。"),
			["Upit izveštaja je obnovljen."] = ("The report query has been renewed.", "报表查询已更新。"),
			["Novi upit nije sačuvan u izveštaj."] = ("The new query was not saved to the report.", "新查询未保存到报表中。"),
			["Možete sačuvati najviše {0} izveštaja."] = ("You can save at most {0} reports.", "最多可保存 {0} 个报表。"),
			["Naziv može imati najviše {0} znakova."] = ("The name can have at most {0} characters.", "名称最多可包含 {0} 个字符。"),

			// Stranica greške
			["Greška"] = ("Error", "错误"),
			["Greška."] = ("Error.", "错误。"),
			["Došlo je do greške prilikom obrade zahteva."] = ("An error occurred while processing your request.", "处理请求时发生错误。"),
		};
	}

	/// <summary>Poruke validacije (DataAnnotations) na izabranom jeziku, preko ErrorMessageResourceType = typeof(Poruke).</summary>
	public static class Poruke
	{
		public static string UnesiteKorisnickoIme => Jezik.T("Unesite korisničko ime.");
		public static string UnesiteLozinku => Jezik.T("Unesite lozinku.");
		public static string UnesiteTrenutnuLozinku => Jezik.T("Unesite trenutnu lozinku.");
		public static string UnesiteNovuLozinku => Jezik.T("Unesite novu lozinku.");
		public static string KorisnickoImeNajvise50 => Jezik.T("Korisničko ime može imati najviše 50 znakova.");
		public static string LozinkaNajvise50 => Jezik.T("Lozinka može imati najviše 50 znakova.");
		public static string LozinkeSeNePoklapaju => Jezik.T("Lozinke se ne poklapaju.");
		public static string UnesiteNaziv => Jezik.T("Unesite naziv.");
		public static string NazivNajvise100 => Jezik.T("Naziv može imati najviše 100 znakova.");
		public static string UnesiteMesto => Jezik.T("Unesite mesto.");
		public static string UnesiteAdresu => Jezik.T("Unesite adresu.");
	}
}
