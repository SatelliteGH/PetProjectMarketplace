namespace PetProject.API.Features.Products.GetProducts;

public sealed record GetProductsRequest(int? CategoryId = null,
                                        decimal? MinPrice = null,
                                        decimal? MaxPrice = null,
                                        int? SellerProfileId = null);