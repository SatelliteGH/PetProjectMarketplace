using FluentValidation;
using PetProject.API.Features.Carts;
using PetProject.API.Features.Categories;
using PetProject.API.Features.Chat;
using PetProject.API.Features.Orders;
using PetProject.API.Features.Products;
using PetProject.API.Features.Products.CreateProduct;
using PetProject.API.Features.Users;

namespace PetProject.API.Bootstrap;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection App_AddApplicationServices(this IServiceCollection services)
    {
        // validation
        services.AddValidatorsFromAssemblyContaining<CreateProductRequestValidator>();


        // modules
        services.AddProductsModule()
                .AddCartsModule()
                .AddCategoriesModule()
                .AddOrdersModule()
                .AddChatModule()
                .AddUsersModule();

        return services;
    }
}
