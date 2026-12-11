using System.Security.Claims;
using Microsoft.Extensions.Caching.Distributed;
using PetProject.API.Features.Carts;
using PetProject.API.Features.Categories;
using PetProject.API.Features.Chat;
using PetProject.API.Features.Orders;
using PetProject.API.Features.Products;
using PetProject.API.Features.Users;
using PetProject.API.Infrastructure.Persistence;
using Swashbuckle.AspNetCore.SwaggerUI;

namespace PetProject.API.Bootstrap;

public static class WebApplicationExtensions
{
    public static WebApplication App_MapApplicationEndpoints(this WebApplication app)
    {
        app.MapProductsModule();
        app.MapCartsModule();
        app.MapCategoriesModule();
        app.MapOrdersModule();
        app.MapChatModule();
        app.MapUsersModule();

        // test
        app.MapGet("/api/users/me", (ClaimsPrincipal user) =>
            {
                string? userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
                return Results.Ok(new { UserId = userId });
            })
           .RequireAuthorization();

        app.MapGet("/db-check", async (AppDbContext db) =>
        {
            bool canConnect = await db.Database.CanConnectAsync();

            return Results.Ok(new
            {
                DatabaseConnected = canConnect
            });
        });

        app.MapGet("/redis-test", async (IDistributedCache cache) =>
        {
            await cache.SetStringAsync("test", "Hello Redis");
            string? value = await cache.GetStringAsync("test");

            return Results.Ok(value);
        });

        return app;
    }


    public static WebApplication App_DevelopmentOptions(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.UseStaticFiles();
            app.MapOpenApi();
            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/openapi/v1.json", "PetProject API");
                options.ConfigObject.PersistAuthorization = true;

                options.DocExpansion(DocExpansion.None);
                options.EnableFilter();

                options.InjectJavascript("/swagger-ui/custom.js");
            });

            app.App_MapDevelopmentAuth();
        }

        return app;
    }
}
