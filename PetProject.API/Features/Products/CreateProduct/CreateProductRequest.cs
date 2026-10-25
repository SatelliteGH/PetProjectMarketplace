namespace PetProject.API.Features.Products.CreateProduct;

public sealed record CreateProductRequest(string Name,
                                          string Description,
                                          decimal Price,
                                          int CategoryId,
                                            int SellerProfileId);