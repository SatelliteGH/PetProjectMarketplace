using PetProject.API.Features.Products.CreateProduct;
using PetProject.API.Features.Products.GetProducts;
using PetProject.API.Features.Products.PublishProduct;
using PetProject.API.Features.Products.UpdateProduct;

namespace PetProject.API.Features.Products;

public static class ProductsModule
{
    public static IServiceCollection AddProductsModule(this IServiceCollection services)
    {
        services.AddScoped<ProductCatalogQuery>();
        services.AddScoped<GetProductsHandler>();
        services.AddScoped<CreateProductHandler>();
        services.AddScoped<UpdateProductHandler>();
        services.AddScoped<PublishProductHandler>();

        return services;
    }


    public static IEndpointRouteBuilder MapProductsModule(this IEndpointRouteBuilder app)
    {
        app.MapGetProductsEndpoint();
        app.MapCreateProductEndpoint();
        app.MapUpdateProductEndpoint();
        app.MapPublishProductEndpoint();

        return app;
    }
}
