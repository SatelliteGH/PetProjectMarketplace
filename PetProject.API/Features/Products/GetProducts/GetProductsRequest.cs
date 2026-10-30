namespace PetProject.API.Features.Products.GetProducts;

public sealed record GetProductsRequest(int? CategoryId,
                                        decimal? MinPrice,
                                        decimal? MaxPrice,
                                        int? SellerProfileId);