using FluentValidation;
using Microsoft.AspNetCore.Identity;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Carts.AddItemToCart;
using PetProject.API.Features.Carts.ClearCart;
using PetProject.API.Features.Carts.CreateCart;
using PetProject.API.Features.Carts.GetCart;
using PetProject.API.Features.Carts.GetCarts;
using PetProject.API.Features.Carts.RemoveItemFromCart;
using PetProject.API.Features.Carts.Services;
using PetProject.API.Features.Carts.SetDefaultCart;
using PetProject.API.Features.Carts.UpdateCartItem;
using PetProject.API.Features.Categories.CreateCategory;
using PetProject.API.Features.Categories.GetCategories;
using PetProject.API.Features.Products.CreateProduct;
using PetProject.API.Features.Products.GetProducts;
using PetProject.API.Features.Products.PublishProduct;
using PetProject.API.Features.Products.UpdateProduct;
using PetProject.API.Features.Orders.CancelOrderItem;
using PetProject.API.Features.Orders.ConfirmOrderItem;
using PetProject.API.Features.Orders.CreateOrder;
using PetProject.API.Features.Orders.GetOrder;
using PetProject.API.Features.Orders.GetOrders;
using PetProject.API.Features.Orders.GetSellerOrderItems;
using PetProject.API.Features.Orders.Realtime;
using PetProject.API.Features.Orders.SellerCancelOrderItem;
using PetProject.API.Features.Orders.Services;
using PetProject.API.Features.Users.LoginUser;
using PetProject.API.Features.Users.RegisterUser;

namespace PetProject.API.Bootstrap;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection App_AddApplicationServices(this IServiceCollection services)
    {
        // validation
        services.AddValidatorsFromAssemblyContaining<CreateProductRequestValidator>();


        // handlers
        // products
        services.AddScoped<GetProductsHandler>();
        services.AddScoped<CreateProductHandler>();
        services.AddScoped<UpdateProductHandler>();
        services.AddScoped<PublishProductHandler>();
        // carts
        services.AddScoped<CartService>();
        services.AddScoped<AddItemToCartHandler>();
        services.AddScoped<RemoveItemFromCartHandler>();
        services.AddScoped<ClearCartHandler>();
        services.AddScoped<GetCartHandler>();
        services.AddScoped<GetCartsHandler>();
        services.AddScoped<CreateCartHandler>();
        services.AddScoped<SetDefaultCartHandler>();
        services.AddScoped<UpdateCartItemHandler>();
        // categories
        services.AddScoped<GetCategoriesHandler>();
        services.AddScoped<CreateCategoryHandler>();
        // orders
        services.AddScoped<CreateOrderHandler>();
        services.AddScoped<GetOrdersHandler>();
        services.AddScoped<GetOrderHandler>();
        services.AddScoped<GetSellerOrderItemsHandler>();
        services.AddScoped<ConfirmOrderItemHandler>();
        services.AddScoped<CancelOrderItemHandler>();
        services.AddScoped<SellerCancelOrderItemHandler>();
        services.AddScoped<IOrderItemCancellationService, OrderItemCancellationService>();
        services.AddScoped<IOrderRealtimeNotifier, SignalROrderRealtimeNotifier>();
        // users
        services.AddScoped<RegisterUserHandler>();
        services.AddScoped<LoginUserHandler>();


        // password hashing
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

        return services;
    }
}