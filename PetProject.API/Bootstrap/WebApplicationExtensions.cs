using System.Security.Claims;
using Microsoft.Extensions.Caching.Distributed;
using PetProject.API.Features.Carts.AddItemToCart;
using PetProject.API.Features.Carts.ClearCart;
using PetProject.API.Features.Carts.CreateCart;
using PetProject.API.Features.Carts.GetCart;
using PetProject.API.Features.Carts.GetCarts;
using PetProject.API.Features.Carts.RemoveItemFromCart;
using PetProject.API.Features.Carts.SetDefaultCart;
using PetProject.API.Features.Carts.UpdateCartItem;
using PetProject.API.Features.Categories.CreateCategory;
using PetProject.API.Features.Categories.GetCategories;
using PetProject.API.Features.Orders.CancelOrderItem;
using PetProject.API.Features.Orders.ConfirmOrderItem;
using PetProject.API.Features.Orders.CreateOrder;
using PetProject.API.Features.Orders.GetOrder;
using PetProject.API.Features.Orders.GetOrders;
using PetProject.API.Features.Orders.GetSellerOrderItems;
using PetProject.API.Features.Orders.Realtime;
using PetProject.API.Features.Orders.SellerCancelOrderItem;
using PetProject.API.Features.Products.CreateProduct;
using PetProject.API.Features.Products.GetProducts;
using PetProject.API.Features.Products.PublishProduct;
using PetProject.API.Features.Products.UpdateProduct;
using PetProject.API.Features.Users;
using PetProject.API.Features.Users.LoginUser;
using PetProject.API.Features.Users.RegisterUser;
using PetProject.API.Infrastructure.Persistence;
using Swashbuckle.AspNetCore.SwaggerUI;

namespace PetProject.API.Bootstrap;

public static class WebApplicationExtensions
{
    public static WebApplication App_MapApplicationEndpoints(this WebApplication app)
    {
        // products
        app.MapGetProductsEndpoint();
        app.MapCreateProductEndpoint();
        app.MapUpdateProductEndpoint();
        app.MapPublishProductEndpoint();

        // carts
        app.MapGetCartEndpoint();
        app.MapGetCartsEndpoint();
        app.MapCreateCartEndpoint();
        app.MapAddItemToCartEndpoint();
        app.MapRemoveItemFromCartEndpoint();
        app.MapClearCartEndpoint();
        app.MapSetDefaultCartEndpoint();
        app.MapUpdateCartItemEndpoint();

        // categories
        app.MapCreateCategoryEndpoint();
        app.MapGetCategoriesEndpoint();

        // orders
        app.MapCreateOrderEndpoint();
        app.MapGetOrdersEndpoint();
        app.MapGetOrderEndpoint();
        app.MapGetSellerOrderItemsEndpoint();
        app.MapConfirmOrderItemEndpoint();
        app.MapCancelOrderItemEndpoint();
        app.MapSellerCancelOrderItemEndpoint();
        app.MapHub<OrderHub>("/hubs/orders");

        // users
        app.MapRegisterUserEndpoint();
        app.MapLoginUserEndpoint();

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