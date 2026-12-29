using Fox_API_MP_Local;
using Fox_API_MP_Local.Models;
using Fox_API_MP_Local.Utils;
using Microsoft.Data.SqlClient;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// upozorenja i greske servera idu u logs\dijagnostika_*.log (Utils\Dijagnostika.cs)
builder.Logging.AddProvider(new DijagnostikaLoggerProvider());
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
	c.SwaggerDoc("v1", new OpenApiInfo { Title = " Fox MP API local", Version = "v" + Globals.TekucaVerzijaAplikacije });
	c.ResolveConflictingActions(apiDescriptions => apiDescriptions.First());
});
//builder.Services.AddSingleton<DailyTaskService>();
builder.Services.AddSingleton<SocketManagerN2>();
builder.Services.AddScoped<IFileLogger, FileLogger>();
builder.Services.AddScoped<IEmailService, EmailService>();
//builder.Services.AddHostedService(provider => provider.GetRequiredService<DailyTaskService>());
builder.Services.AddHostedService<DailyTaskService>();
// FOX lojalnost: uskladjivanje loyalty podataka sa centralom (aplikacija za telefon), svakog minuta
builder.Services.AddHostedService<LoyaltySinhronizacijaServis>();

builder.Services.AddCors(options =>
{
	options.AddPolicy("CorsPolicy", policy =>
	{
		policy
			.AllowAnyHeader()
			.AllowAnyMethod()
			.AllowCredentials()
			.SetIsOriginAllowed(_ => true); // dev / test
	});
});

builder.Services.AddSignalR();

var app = builder.Build();

// pracenje rada servisa: mora da bude prvo u nizu, da obuhvati svaki zahtev
Dijagnostika.Pokreni(app);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
	app.UseDeveloperExceptionPage();
	app.UseSwagger(c =>
	{
		c.RouteTemplate = "/swagger/{documentName}/swagger.json";
	});
	app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", " Fox MP API local v" + Globals.TekucaVerzijaAplikacije));
}
app.UseSwagger(c =>
{
	c.RouteTemplate = "/swagger/{documentName}/swagger.json";
});
app.UseSwaggerUI(c =>
{
	c.SwaggerEndpoint("/swagger/v1/swagger.json", "Fox MP API local V" + Globals.TekucaVerzijaAplikacije); //originally "./swagger/v1/swagger.json"
});

try
{
	for (int i = 0; i < 30; i++)
	{
		try
		{
			using SqlConnection con = new SqlConnection(Globals.DajKonekcijuZaGlavnuBazu());

			con.Open();

			break;
		}
		catch (Exception ex)
		{
			Dijagnostika.Upisi("UPOZORENJE", $"Pokretanje: baza nije dostupna, pokusaj {i + 1}/30: {ex.Message}");
			await Task.Delay(5000);
		}
	}

	DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

	var kolone = new List<ColumnDefinition>
	{
		new ColumnDefinition
		{
			Name = "EmailZaKnjigovodju",
			DataType = "NVARCHAR(150)"
		}
	};

	dbtool.DaLiKolonePostoje("dbo", "SetovanjaZaProdavnicu", kolone);

	var kolone2 = new List<ColumnDefinition>
	{
		new ColumnDefinition
		{
			Name = "Refundacija",
			DataType = "BIT",
			DefaultValue = "0"
		}
	};

	dbtool.DaLiKolonePostoje("dbo", "FiskalniRacunPFR", kolone2);

	

	var kolone3 = new List<ColumnDefinition>
	{
		new ColumnDefinition
		{
			Name = "Bekap",
			DataType = "BIT",
			DefaultValue = "0"
		}
	};

	dbtool.DaLiKolonePostoje("dbo", "Nalepnica", kolone3);

	var kolone4 = new List<ColumnDefinition>
	{
		new ColumnDefinition
		{
			Name = "Kasir",
			DataType = "INT",
			DefaultValue = "0"
		}
	};
	dbtool.DaLiKolonePostoje("dbo", "FiskalniRacun", kolone4);

	// FOX lojalnost: izvor rabata na stavci, tekst (Bez popusta / Akcija / Rabat / Rabat na sve / Vaucer; kasnije lojalnost)
	var koloneIzvorRabata = new List<ColumnDefinition>
	{
		new ColumnDefinition { Name = "IzvorRabata", DataType = "NVARCHAR(20)", IsNullable = false, DefaultValue = "N'Bez popusta'" }
	};
	dbtool.DaLiKolonePostoje("dbo", "FiskalniRacunStavke", koloneIzvorRabata);

	//var kolone5 = new List<ColumnDefinition>
	//{
	//	new ColumnDefinition
	//	{
	//		Name = "Popust",
	//		DataType = "DECIMAL(10,2)",
	//		DefaultValue = "0"
	//	},
	//	new ColumnDefinition
	//	{
	//		Name = "PopustAktivan",
	//		DataType = "BIT",
	//		DefaultValue = "0"
	//	}
	//};
	//dbtool.DaLiKolonePostoje("dbo", "Lager", kolone5);

	dbtool.KreirajTabeluSifarnikKasira();
	dbtool.KreirajTabeluPreuzetiNoviKasiri();
	dbtool.KreirajTabeluFRStavkeBekapLog();

	// FOX lojalnost: SQL skriptovi za bazu prodavnice (loyalty tabele, kolone, pogledi, trigeri) pustaju se sami,
	// jednom po verziji skripta - vise ne treba rucno pustati 21_Prodavnica_SVE_Tabele.sql i 20_Prevodi_SVI_Prodavnica.sql
	BazaSkriptovi.PustiSkriptove(Globals.DajKonekcijuZaGlavnuBazu());

	Globals.setZaProdavnicu = dbtool.DajSetovanjaZaProdavnicuAsync();

	LoggerFile.Log("Stovanja email: " + Globals.setZaProdavnicu.EMailZaPromet + " termin: " + Globals.setZaProdavnicu.TerminZaPromet);

	Globals.KonekcijaAPI = "http://185.190.153.249:7270/Maloprodaja/api";

	if (await Globals.PingHostAsync("185.190.153.249", 2000) == false)
	{
		if (await Globals.PingHostAsync("89.216.26.169", 2000) == false)
		{
			LoggerFile.Log("Oba pinga neuspešna.");
		}
		else
		{
			Globals.KonekcijaAPI = "http://89.216.26.169:7270/Maloprodaja/api";
		}
	}
	LoggerFile.Log("URL: " + Globals.setZaProdavnicu.IpAdresaWEBServera + " , " + Globals.setZaProdavnicu.NazivBaze);
}
catch(Exception e)
{
	Console.WriteLine(e.ToString());
	Dijagnostika.Upisi("GRESKA", "Pokretanje nije zavrseno, servis radi sa nepotpunim podesavanjima: " + e);
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseCors("CorsPolicy");
app.UseAuthorization();

app.MapControllers();

app.MapHub<SyncHub>("/syncHub");

app.UseWebSockets();


app.Run();
