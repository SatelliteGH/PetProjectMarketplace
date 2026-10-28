namespace PetProject.API.Features.Products.UpdateProduct;

public sealed record UpdateProductRequest(string? Name,
                                          string? Description,
                                          decimal? Price,
                                          int? CategoryId);