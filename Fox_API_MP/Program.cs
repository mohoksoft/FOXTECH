using Fox_API_MP;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton<SocketManagerN2>();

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

app.UseAuthorization();

app.MapControllers();

app.UseWebSockets();

app.Run();
