using PetProject.API.Features.Categories.CreateCategory;
using PetProject.API.Features.Categories.GetCategories;

namespace PetProject.API.Features.Categories;

public static class CategoriesModule
{
    public static IServiceCollection AddCategoriesModule(this IServiceCollection services)
    {
        services.AddScoped<GetCategoriesHandler>();
        services.AddScoped<CreateCategoryHandler>();

        return services;
    }


    public static IEndpointRouteBuilder MapCategoriesModule(this IEndpointRouteBuilder app)
    {
        app.MapCreateCategoryEndpoint();
        app.MapGetCategoriesEndpoint();

        return app;
    }
}
