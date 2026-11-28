using PetProject.API.Features.Carts.AddItemToCart;
using PetProject.API.Features.Carts.ClearCart;
using PetProject.API.Features.Carts.CreateCart;
using PetProject.API.Features.Carts.GetCart;
using PetProject.API.Features.Carts.GetCarts;
using PetProject.API.Features.Carts.RemoveItemFromCart;
using PetProject.API.Features.Carts.Services;
using PetProject.API.Features.Carts.SetDefaultCart;
using PetProject.API.Features.Carts.UpdateCartItem;

namespace PetProject.API.Features.Carts;

public static class CartsModule
{
    public static IServiceCollection AddCartsModule(this IServiceCollection services)
    {
        services.AddScoped<CartService>();
        services.AddScoped<AddItemToCartHandler>();
        services.AddScoped<RemoveItemFromCartHandler>();
        services.AddScoped<ClearCartHandler>();
        services.AddScoped<GetCartHandler>();
        services.AddScoped<GetCartsHandler>();
        services.AddScoped<CreateCartHandler>();
        services.AddScoped<SetDefaultCartHandler>();
        services.AddScoped<UpdateCartItemHandler>();

        return services;
    }


    public static IEndpointRouteBuilder MapCartsModule(this IEndpointRouteBuilder app)
    {
        app.MapGetCartEndpoint();
        app.MapGetCartsEndpoint();
        app.MapCreateCartEndpoint();
        app.MapAddItemToCartEndpoint();
        app.MapRemoveItemFromCartEndpoint();
        app.MapClearCartEndpoint();
        app.MapSetDefaultCartEndpoint();
        app.MapUpdateCartItemEndpoint();

        return app;
    }
}
