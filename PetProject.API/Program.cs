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

app.MapGet("/db-check", async (AppDbContext db) =>
{
    bool canConnect = await db.Database.CanConnectAsync();

    return Results.Ok(new
    {
        DatabaseConnected = canConnect
    });
});


app.Run();