using System.Diagnostics;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PetProject.API.Common.Pagination;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Products;
using PetProject.API.Features.Products.GetProducts;
using PetProject.API.Infrastructure.Persistence;
using PetProject.API.Observability;

public sealed class GetProductsHandler(AppDbContext dbContext)
{
    private const int CursorVersion = 1;


    public async Task<CursorPage<ProductResponse>> Handle(GetProductsRequest request,
                                                          CancellationToken cancellationToken = default)
    {
        using Activity? activity = Telemetry.ActivitySource.StartActivity(nameof(GetProductsHandler));

        activity?.AddTag("products.category_id", request.CategoryId);
        activity?.AddTag("products.min_price", request.MinPrice);
        activity?.AddTag("products.max_price", request.MaxPrice);
        activity?.AddTag("products.seller_profile_id", request.SellerProfileId);
        activity?.AddTag("products.sort_by", request.SortBy);
        activity?.AddTag("products.sort_direction", request.SortDirection);

        IQueryable<Product> query = dbContext.Products
                                             .AsNoTracking()
                                             .Where(product => product.IsPublished);

        if (request.CategoryId.HasValue)
        {
            query = query.Where(product => product.CategoryId == request.CategoryId.Value);
        }

        if (request.MinPrice.HasValue)
        {
            query = query.Where(product => product.Price >= request.MinPrice.Value);
        }

        if (request.MaxPrice.HasValue)
        {
            query = query.Where(product => product.Price <= request.MaxPrice.Value);
        }

        if (request.SellerProfileId.HasValue)
        {
            query = query.Where(product => product.SellerProfileId == request.SellerProfileId.Value);
        }

        if (request.Cursor is not null)
        {
            ParsedProductCursor cursor = ParseCursor(request.Cursor, request.SortBy, request.SortDirection);

            query = ApplySeek(query, cursor, request.SortBy, request.SortDirection);
        }

        IQueryable<Product> ordered = ApplyOrdering(query, request.SortBy, request.SortDirection);

        IQueryable<ProductResponse> responses =
            ordered.Select(product => new ProductResponse(product.Id,
                                                          product.Name,
                                                          product.Description,
                                                          product.Price,
                                                          product.PublishedAt,
                                                          product.CategoryId,
                                                          product.Category.Name,
                                                          product.SellerProfile.StoreName));

        return await responses.ToCursorPageAsync(request.Limit,
                                                 response => CursorCodec.Encode(BuildCursor(response,
                                                                                            request.SortBy,
                                                                                            request.SortDirection)),
                                                 cancellationToken);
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
                                                 ParsedProductCursor cursor,
                                                 ProductSortField sortBy,
                                                 SortDirection direction)
    {
        return sortBy switch
        {
            ProductSortField.PublishedAt => ApplyPublishedAtSeek(query, cursor, direction),

            ProductSortField.Price => direction == SortDirection.Asc
                ? query.Where(p => p.Price > cursor.Price || (p.Price == cursor.Price && p.Id > cursor.Id))
                : query.Where(p => p.Price < cursor.Price || (p.Price == cursor.Price && p.Id < cursor.Id)),

            ProductSortField.Name => direction == SortDirection.Asc
                ? query.Where(p => string.Compare(p.Name, cursor.Name) > 0 || (p.Name == cursor.Name && p.Id > cursor.Id))
                : query.Where(p => string.Compare(p.Name, cursor.Name) < 0 || (p.Name == cursor.Name && p.Id < cursor.Id)),

            _ => throw new ArgumentOutOfRangeException(nameof(sortBy), sortBy, null)
        };
    }


    private static IQueryable<Product> ApplyPublishedAtSeek(IQueryable<Product> query,
                                                            ParsedProductCursor cursor,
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


    private static ParsedProductCursor ParseCursor(string rawCursor,
                                                   ProductSortField sortBy,
                                                   SortDirection direction)
    {
        if (!CursorCodec.TryDecode(rawCursor, out ProductCursor? cursor) || cursor is null)
            throw new InvalidCursorException();

        bool sortMatches = Enum.TryParse(cursor.SortBy, ignoreCase: true, out ProductSortField cursorSort) && cursorSort == sortBy;

        bool directionMatches = Enum.TryParse(cursor.Direction, ignoreCase: true, out SortDirection cursorDirection) && cursorDirection == direction;

        bool valueParsed = TryParseValue(cursor.Value,
                                         sortBy,
                                         out DateTimeOffset publishedAt,
                                         out decimal price,
                                         out string? name);

        if (cursor.V != CursorVersion || !sortMatches || !directionMatches || !valueParsed)
            throw new InvalidCursorException();

        return new ParsedProductCursor(publishedAt, price, name, cursor.Id);
    }


    private static bool TryParseValue(string? value,
                                      ProductSortField sortBy,
                                      out DateTimeOffset publishedAt,
                                      out decimal price,
                                      out string? name)
    {
        publishedAt = default;
        price = default;
        name = null;

        if (string.IsNullOrEmpty(value))
            return false;

        switch (sortBy)
        {
            case ProductSortField.PublishedAt:
                return DateTimeOffset.TryParse(value,
                                               CultureInfo.InvariantCulture,
                                               DateTimeStyles.RoundtripKind,
                                               out publishedAt);

            case ProductSortField.Price:
                return decimal.TryParse(value,
                                        NumberStyles.Number,
                                        CultureInfo.InvariantCulture,
                                        out price);

            case ProductSortField.Name:
                name = value;
                return true;

            default:
                return false;
        }
    }


    private static ProductCursor BuildCursor(ProductResponse response,
                                             ProductSortField sortBy,
                                             SortDirection direction)
    {
        string value = sortBy switch
        {
            ProductSortField.PublishedAt => (response.PublishedAt ?? DateTimeOffset.MinValue)
               .ToString("O", CultureInfo.InvariantCulture),

            ProductSortField.Price => response.Price.ToString(CultureInfo.InvariantCulture),

            ProductSortField.Name => response.Name,

            _ => throw new ArgumentOutOfRangeException(nameof(sortBy), sortBy, null)
        };

        return new ProductCursor(CursorVersion, sortBy.ToString(), direction.ToString(), value, response.Id);
    }


    private sealed record ProductCursor(int V,
                                        string? SortBy,
                                        string? Direction,
                                        string? Value,
                                        int Id);

    private readonly record struct ParsedProductCursor(DateTimeOffset PublishedAt,
                                                       decimal Price,
                                                       string? Name,
                                                       int Id);
}