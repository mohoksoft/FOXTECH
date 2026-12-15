using Fox_API_MP;
using Fox_API_MP.SignalR;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSignalR();

builder.Services.AddSingleton<SocketManagerN2>();

// Lojalnost - aplikacija za telefon (Controllers\LoyaltyController.cs, api/lojalnost/...)
builder.Services.AddSingleton<Fox_API_MP.Utils.ILoyaltyMejl, Fox_API_MP.Utils.LoyaltyMejl>();
builder.Services.AddSingleton<Fox_API_MP.Utils.LoyaltyAppServis>(sp =>
	new Fox_API_MP.Utils.LoyaltyAppServis(sp.GetRequiredService<Fox_API_MP.Utils.ILoyaltyMejl>()));
builder.Services.AddSingleton<Fox_API_MP.Utils.LoyaltySinhronizacijaCentrala>(_ => new Fox_API_MP.Utils.LoyaltySinhronizacijaCentrala());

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

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
	app.UseDeveloperExceptionPage();
	app.UseSwagger(c =>
	{
		c.RouteTemplate = "/swagger/{documentName}/swagger.json";
	});
	app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", " Fox MP API local v2.1"));
}
app.UseSwagger(c =>
{
	c.RouteTemplate = "/swagger/{documentName}/swagger.json";
});
app.UseSwaggerUI(c =>
{
	c.SwaggerEndpoint("/swagger/v1/swagger.json", "Fox MP API local V2.1"); //originally "./swagger/v1/swagger.json"
});

app.UseHttpsRedirection();
app.UseRouting();
app.UseCors("CorsPolicy");
app.UseAuthorization();

app.MapControllers();

app.MapHub<FoxMPHub>("/FoxMPHub");

app.UseWebSockets();

app.Run();
