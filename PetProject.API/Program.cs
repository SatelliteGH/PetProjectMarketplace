using FluentValidation;
using Microsoft.EntityFrameworkCore;
using PetProject.API.Features.Categories.CreateCategory;
using PetProject.API.Features.Categories.GetCategories;
using PetProject.API.Features.Products.CreateProduct;
using PetProject.API.Features.Products.GetProducts;
using PetProject.API.Infrastructure.Persistence;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));


// validation
builder.Services.AddValidatorsFromAssemblyContaining<CreateProductRequestValidator>();

// handlers
builder.Services.AddScoped<GetProductsHandler>();
builder.Services.AddScoped<CreateProductHandler>();

builder.Services.AddScoped<GetCategoriesHandler>();
builder.Services.AddScoped<CreateCategoryHandler>();


builder.Services.AddOpenApi();

WebApplication app = builder.Build();

// endpoints
app.MapGetProductsEndpoint();
app.MapCreateProductEndpoint();

app.MapCreateCategoryEndpoint();
app.MapGetCategoriesEndpoint();


if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => { options.SwaggerEndpoint("/openapi/v1.json", "PetProject API"); });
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