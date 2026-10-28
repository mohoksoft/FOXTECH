using System.Globalization;
using Fox_Web_Shop_App_Blazor.Components;
using Fox_Web_Shop_App_Blazor.Data;
using Fox_Web_Shop_App_Blazor.Models;
using Fox_Web_Shop_App_Blazor.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Kultura (format datuma i iznosa)
var kultura = new CultureInfo(builder.Configuration["Aplikacija:Kultura"] ?? "sr-Latn-RS");
CultureInfo.DefaultThreadCurrentCulture = kultura;
CultureInfo.DefaultThreadCurrentUICulture = kultura;

builder.Services.AddRazorComponents()
	.AddInteractiveServerComponents();

// Isti konekcioni string za razvoj i server: {SqlServer} se bira po imenu računara (sekcija "SqlServeri").
_ = builder.Configuration.GetConnectionString("ChainShop")
	?? throw new InvalidOperationException("Nedostaje ConnectionStrings:ChainShop u konfiguraciji.");
foreach (var konekcija in builder.Configuration.GetSection("ConnectionStrings").GetChildren().ToList())
{
	if (konekcija.Value?.Contains("{SqlServer}") != true)
		continue;

	var sqlServeri = builder.Configuration.GetSection("SqlServeri");
	var sqlServer = sqlServeri[Environment.MachineName] ?? sqlServeri["*"]
		?? throw new InvalidOperationException($"Nije podešen SQL server za računar {Environment.MachineName} (sekcija SqlServeri).");
	builder.Configuration[konekcija.Path] = konekcija.Value.Replace("{SqlServer}", sqlServer);
}

// Baze: direktan pristup preko EF Core (bez API servisa), connection pooling uključen
builder.Services.AddDbContextFactory<ChainShopDbContext>(options =>
	options.UseSqlServer(builder.Configuration.GetConnectionString("ChainShop"))
		.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking));
builder.Services.AddSingleton<ProdavnicaDbFactory>();

builder.Services.AddSingleton<IPasswordHasher<Korisnik>, PasswordHasher<Korisnik>>();
builder.Services.AddScoped<KorisnikService>();
builder.Services.AddScoped<ProdajaService>();
builder.Services.AddScoped<NovaProdavnicaService>();
builder.Services.AddHttpClient<OllamaService>();
builder.Services.AddScoped<AsistentService>();

// Prijava pri svakom otvaranju aplikacije (videti AktivnePrijave)
builder.Services.AddSingleton<AktivnePrijave>();
builder.Services.AddScoped<CircuitHandler, PrijavaCircuitHandler>();

// Prijava preko kolačića (umesto sesije)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
	.AddCookie(options =>
	{
		options.LoginPath = "/login";
		options.LogoutPath = "/logout";
		options.AccessDeniedPath = "/login";
		options.ExpireTimeSpan = TimeSpan.FromHours(8);
		options.SlidingExpiration = true;
		options.Cookie.Name = "FoxShop.Auth";
		options.Cookie.HttpOnly = true;
		options.Cookie.SameSite = SameSiteMode.Strict;
		options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;

		// Kolačić koji je browser sačuvao, a aplikacija u međuvremenu nije bila otvorena, više ne važi.
		options.Events.OnValidatePrincipal = async context =>
		{
			var prijave = context.HttpContext.RequestServices.GetRequiredService<AktivnePrijave>();
			if (!prijave.JeAktivna(context.Principal?.FindFirst(AktivnePrijave.ClaimTip)?.Value))
			{
				context.RejectPrincipal();
				await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
			}
		};
	});
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
	app.UseExceptionHandler("/Error", createScopeForErrors: true);
	app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapPost("/logout", async (HttpContext context, AktivnePrijave prijave) =>
{
	prijave.Ukloni(context.User.FindFirst(AktivnePrijave.ClaimTip)?.Value);
	await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
	return Results.Redirect("/login");
});

app.MapRazorComponents<App>()
	.AddInteractiveServerRenderMode();

app.Run();
