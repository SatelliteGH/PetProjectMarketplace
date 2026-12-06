using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Products;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Products.GetProducts;

public sealed class ProductCatalogQuery(AppDbContext dbContext)
{
    public IQueryable<Product> Build(GetProductsRequest request)
    {
        IQueryable<Product> query = dbContext.Products
                                             .AsNoTracking()
                                             .Where(product => product.IsPublished);

        query = ApplyFilters(query, request);

        if (request.Cursor is not null)
        {
            ProductCatalogCursor.ParsedCursor cursor = ProductCatalogCursor.Parse(request.Cursor,
                                                                                    request.SortBy,
                                                                                    request.SortDirection);

            query = ApplySeek(query, cursor, request.SortBy, request.SortDirection);
        }

        return ApplyOrdering(query, request.SortBy, request.SortDirection);
    }


    private static IQueryable<Product> ApplyFilters(IQueryable<Product> query,
                                                    GetProductsRequest request)
    {
        if (request.CategoryId.HasValue)
            query = query.Where(product => product.CategoryId == request.CategoryId.Value);

        if (request.MinPrice.HasValue)
            query = query.Where(product => product.Price >= request.MinPrice.Value);

        if (request.MaxPrice.HasValue)
            query = query.Where(product => product.Price <= request.MaxPrice.Value);

        if (request.SellerProfileId.HasValue)
            query = query.Where(product => product.SellerProfileId == request.SellerProfileId.Value);

        return query;
    }


    private static IQueryable<Product> ApplyOrdering(IQueryable<Product> query,
                                                     ProductSortField sortBy,
                                                     SortDirection direction)
    {
        return sortBy switch
        {
            ProductSortField.PublishedAt => direction == SortDirection.Asc
                ? query.OrderBy(product => product.PublishedAt ?? DateTimeOffset.MinValue)
                       .ThenBy(product => product.Id)
                : query.OrderByDescending(product => product.PublishedAt ?? DateTimeOffset.MinValue)
                       .ThenByDescending(product => product.Id),

            ProductSortField.Price => direction == SortDirection.Asc
                ? query.OrderBy(product => product.Price).ThenBy(product => product.Id)
                : query.OrderByDescending(product => product.Price).ThenByDescending(product => product.Id),

            ProductSortField.Name => direction == SortDirection.Asc
                ? query.OrderBy(product => product.Name).ThenBy(product => product.Id)
                : query.OrderByDescending(product => product.Name).ThenByDescending(product => product.Id),

            _ => throw new ArgumentOutOfRangeException(nameof(sortBy), sortBy, null)
        };
    }


    private static IQueryable<Product> ApplySeek(IQueryable<Product> query,
                                                 ProductCatalogCursor.ParsedCursor cursor,
                                                 ProductSortField sortBy,
                                                 SortDirection direction)
    {
        return sortBy switch
        {
            ProductSortField.PublishedAt => ApplyPublishedAtSeek(query, cursor, direction),
            ProductSortField.Price => ApplyPriceSeek(query, cursor, direction),
            ProductSortField.Name => ApplyNameSeek(query, cursor, direction),
            _ => throw new ArgumentOutOfRangeException(nameof(sortBy), sortBy, null)
        };
    }


    private static IQueryable<Product> ApplyPublishedAtSeek(IQueryable<Product> query,
                                                            ProductCatalogCursor.ParsedCursor cursor,
                                                            SortDirection direction)
    {
        DateTimeOffset value = cursor.PublishedAt;

        return direction == SortDirection.Asc
            ? query.Where(product => (product.PublishedAt ?? DateTimeOffset.MinValue) > value ||
                                     ((product.PublishedAt ?? DateTimeOffset.MinValue) == value &&
                                      product.Id > cursor.Id))
            : query.Where(product => (product.PublishedAt ?? DateTimeOffset.MinValue) < value ||
                                     ((product.PublishedAt ?? DateTimeOffset.MinValue) == value &&
                                      product.Id < cursor.Id));
    }


    private static IQueryable<Product> ApplyPriceSeek(IQueryable<Product> query,
                                                      ProductCatalogCursor.ParsedCursor cursor,
                                                      SortDirection direction)
    {
        return direction == SortDirection.Asc
            ? query.Where(product => product.Price > cursor.Price ||
                                     (product.Price == cursor.Price && product.Id > cursor.Id))
            : query.Where(product => product.Price < cursor.Price ||
                                     (product.Price == cursor.Price && product.Id < cursor.Id));
    }


    private static IQueryable<Product> ApplyNameSeek(IQueryable<Product> query,
                                                     ProductCatalogCursor.ParsedCursor cursor,
                                                     SortDirection direction)
    {
        string name = cursor.Name!;

        return direction == SortDirection.Asc
            ? query.Where(product => string.Compare(product.Name, name) > 0 ||
                                     (product.Name == name && product.Id > cursor.Id))
            : query.Where(product => string.Compare(product.Name, name) < 0 ||
                                     (product.Name == name && product.Id < cursor.Id));
    }
}
