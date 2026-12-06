using PetProject.API.Common.Pagination;

namespace PetProject.API.Features.Products.GetProducts;

public sealed record GetProductsRequest(int? CategoryId = null,
                                        decimal? MinPrice = null,
                                        decimal? MaxPrice = null,
                                        int? SellerProfileId = null,
                                        ProductSortField SortBy = ProductSortField.PublishedAt,
                                        SortDirection SortDirection = SortDirection.Desc,
                                        string? Cursor = null,
                                        int Limit = CursorPagination.DefaultLimit);
