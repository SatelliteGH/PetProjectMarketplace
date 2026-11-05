using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Products;
using PetProject.API.Features.Products.Observability;
using PetProject.API.Infrastructure.Persistence;
using PetProject.API.Observability;

namespace PetProject.API.Features.Products.CreateProduct;

public sealed partial class CreateProductHandler(AppDbContext dbContext, ILogger<CreateProductHandler> logger)
{
    public async Task<int> Handle(CreateProductRequest request,
                                  int userId,
                                  CancellationToken cancellationToken = default)
    {
        using Activity? activity = Telemetry.ActivitySource.StartActivity(ProductMetrics.Create.ActivityName);

        try
        {
            TelemetryCallbackHandlerStarted(request, userId, activity);


            int? sellerProfileId = await dbContext.SellerProfiles
                                                  .Where(profile => profile.UserId == userId)
                                                  .Select(profile => (int?)profile.UserId)
                                                  .SingleOrDefaultAsync(cancellationToken);


            if (sellerProfileId is null)
                throw new SellerProfileNotFoundException();

            bool categoryExists = await dbContext.Categories.AnyAsync(category => category.Id == request.CategoryId, cancellationToken);

            if (!categoryExists)
                throw new CategoryNotFoundException(request.CategoryId);


            Product product = new()
            {
                Name = request.Name,
                Description = request.Description,
                Price = request.Price,
                CategoryId = request.CategoryId,
                SellerProfileId = sellerProfileId.Value,
                IsPublished = false
            };

            dbContext.Products.Add(product);
            await dbContext.SaveChangesAsync(cancellationToken);



            TelemetryCallbackProductCreated(activity, product);

            LogProductCreatedSuccessfully(product.Id);
            return product.Id;
        }
        catch (Exception exception)
        {
            activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            throw;
        }
    }


    private static void TelemetryCallbackHandlerStarted(CreateProductRequest request, int userId, Activity? activity)
    {
        activity?.SetTag("user.id", userId);
        activity?.SetTag("product.category_id", request.CategoryId);
    }


    private static void TelemetryCallbackProductCreated(Activity? activity, Product product)
    {
        activity?.AddEvent(new ActivityEvent("ProductCreated", tags: new ActivityTagsCollection
        {
            { "product.id", product.Id }
        }));

        activity?.SetStatus(ActivityStatusCode.Ok);

        ProductMetrics.Create.Created.Add(1);
    }


    [LoggerMessage(LogLevel.Information, "Product {ProductId} was successfully created.")]
    partial void LogProductCreatedSuccessfully(int productId);
}
