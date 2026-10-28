using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Categories.CreateCategory;
using PetProject.API.Features.Categories.GetCategories;
using PetProject.API.Features.Products.CreateProduct;
using PetProject.API.Features.Products.GetProducts;
using PetProject.API.Features.Users.LoginUser;
using PetProject.API.Features.Users.RegisterUser;
using PetProject.API.Infrastructure.Authentication;
using PetProject.API.Infrastructure.Persistence;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.ConfigureHttpJsonOptions(options => { options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()); });


builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();
builder.Services.AddOptions<JwtOptions>()
       .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
       .Validate(options => !string.IsNullOrWhiteSpace(options.SecretKey),
                 "JWT secret key is required.")
       .Validate(options => options.SecretKey.Length >= 32,
                 "JWT secret key must contain at least 32 characters.")
       .Validate(options => !string.IsNullOrWhiteSpace(options.Issuer),
                 "JWT issuer is required.")
       .Validate(options => !string.IsNullOrWhiteSpace(options.Audience),
                 "JWT audience is required.")
       .Validate(options => options.ExpirationMinutes > 0,
                 "JWT expiration must be positive.")
       .ValidateOnStart();

// validation
builder.Services.AddValidatorsFromAssemblyContaining<CreateProductRequestValidator>();

// handlers
builder.Services.AddScoped<GetProductsHandler>();
builder.Services.AddScoped<CreateProductHandler>();

builder.Services.AddScoped<GetCategoriesHandler>();
builder.Services.AddScoped<CreateCategoryHandler>();

builder.Services.AddScoped<RegisterUserHandler>();
builder.Services.AddScoped<LoginUserHandler>();

// password hashing
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();


builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();

WebApplication app = builder.Build();

// endpoints
app.MapGetProductsEndpoint();
app.MapCreateProductEndpoint();

app.MapCreateCategoryEndpoint();
app.MapGetCategoriesEndpoint();

app.MapRegisterUserEndpoint();
app.MapLoginUserEndpoint();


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