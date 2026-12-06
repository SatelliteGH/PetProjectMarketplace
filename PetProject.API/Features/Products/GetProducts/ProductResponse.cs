namespace PetProject.API.Features.Products.GetProducts;

public sealed record ProductResponse(int Id,
                                     string Name,
                                     string Description,
                                     decimal Price,
                                     DateTimeOffset? PublishedAt,
                                     int CategoryId,
                                     string CategoryName,
                                     string StoreName);