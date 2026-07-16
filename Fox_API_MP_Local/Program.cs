using Fox_API_MP_Local;
using Fox_API_MP_Local.Models;
using Fox_API_MP_Local.Utils;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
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

	Globals.setZaProdavnicu = dbtool.DajSetovanjaZaProdavnicu();

	LoggerFile.Log("Stovanja email: " + Globals.setZaProdavnicu.EMailZaPromet + " termin: " + Globals.setZaProdavnicu.TerminZaPromet);

	if (await Globals.PingHostAsync("185.190.153.249", 2000) == false)
	{
		if (await Globals.PingHostAsync("89.216.26.169", 2000) == true)
			Globals.KonekcijaAPI = Globals.setZaProdavnicu.IpAdresaWEBServera + "/api";
	}
	else
		Globals.KonekcijaAPI = Globals.setZaProdavnicu.IpAdresaWEBServera + "/api";

}
catch(Exception e)
{
	Console.WriteLine(e.ToString());
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseCors("CorsPolicy");
app.UseAuthorization();

app.MapControllers();

app.MapHub<SyncHub>("/syncHub");

app.UseWebSockets();


app.Run();
