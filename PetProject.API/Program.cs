using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Categories.CreateCategory;
using PetProject.API.Features.Categories.GetCategories;
using PetProject.API.Features.Products.CreateProduct;
using PetProject.API.Features.Products.GetProducts;
using PetProject.API.Features.Products.PublishProduct;
using PetProject.API.Features.Products.UpdateProduct;
using PetProject.API.Features.Users.LoginUser;
using PetProject.API.Features.Users.RegisterUser;
using PetProject.API.Infrastructure.Authentication;
using PetProject.API.Infrastructure.Authorization;
using PetProject.API.Infrastructure.Persistence;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.ConfigureHttpJsonOptions(options => { options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()); });


builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();

builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddAuthorizationWithPolicies();

builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

// validation
builder.Services.AddValidatorsFromAssemblyContaining<CreateProductRequestValidator>();

// handlers
builder.Services.AddScoped<GetProductsHandler>();
builder.Services.AddScoped<CreateProductHandler>();
builder.Services.AddScoped<UpdateProductHandler>();
builder.Services.AddScoped<PublishProductHandler>();

builder.Services.AddScoped<GetCategoriesHandler>();
builder.Services.AddScoped<CreateCategoryHandler>();

builder.Services.AddScoped<RegisterUserHandler>();
builder.Services.AddScoped<LoginUserHandler>();

// password hashing
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();


builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>();

        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Введите JWT access token."
        };

        return Task.CompletedTask;
    });

    options.AddOperationTransformer((operation, context, cancellationToken) =>
    {
        if (context.Description.ActionDescriptor.EndpointMetadata.OfType<IAuthorizeData>().Any())
        {
            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
            });
        }

        return Task.CompletedTask;
    });
});
builder.Services.AddEndpointsApiExplorer();

WebApplication app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

// endpoints
app.MapGetProductsEndpoint();
app.MapCreateProductEndpoint();
app.MapUpdateProductEndpoint();
app.MapEndpointEndpoint();

app.MapCreateCategoryEndpoint();
app.MapGetCategoriesEndpoint();

app.MapRegisterUserEndpoint();
app.MapLoginUserEndpoint();


if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "PetProject API");
        options.ConfigObject.PersistAuthorization = true;
    });

}

app.UseHttpsRedirection();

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


app.Run();