using Microsoft.EntityFrameworkCore;
using PetProject.API;
using PetProject.API.Infrastructure.Persistence;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));


builder.Services.AddOpenApi();

WebApplication app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
                                "/openapi/v1.json",
                                "PetProject API");
    });
}

app.UseHttpsRedirection();

string[] summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
    {
        WeatherForecast[] forecast = Enumerable.Range(1, 5).Select(index =>
                                                                       new WeatherForecast
                                                                           (
                                                                            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
                                                                            Random.Shared.Next(-20, 55),
                                                                            summaries[Random.Shared.Next(summaries.Length)]
                                                                           ))
                                               .ToArray();
        return forecast;
    })
   .WithName("GetWeatherForecast");

app.MapGet("/", () => "Hello World!");

app.MapGet("/db-check", async (AppDbContext db) =>
{
    bool canConnect = await db.Database.CanConnectAsync();

    return Results.Ok(new
    {
        DatabaseConnected = canConnect
    });
});


app.Run();

namespace PetProject.API
{
    record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
    {
        public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
    }
}