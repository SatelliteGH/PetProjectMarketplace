using System.Globalization;
using PetProject.API.Common.Pagination;
using PetProject.API.Domain.Exceptions;

namespace PetProject.API.Features.Products.GetProducts;

public static class ProductCatalogCursor
{
    private const int Version = 1;


    public static string Create(ProductResponse response,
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

        return CursorCodec.Encode(new Cursor(Version, sortBy.ToString(), direction.ToString(), value, response.Id));
    }


    public static ParsedCursor Parse(string rawCursor,
                                     ProductSortField sortBy,
                                     SortDirection direction)
    {
        if (!CursorCodec.TryDecode(rawCursor, out Cursor? cursor) || cursor is null)
            throw new InvalidCursorException();

        bool sortMatches = Enum.TryParse(cursor.SortBy, ignoreCase: true, out ProductSortField cursorSort) &&
                           cursorSort == sortBy;

        bool directionMatches = Enum.TryParse(cursor.Direction, ignoreCase: true, out SortDirection cursorDirection) &&
                                cursorDirection == direction;

        bool valueParsed = TryParseValue(cursor.Value,
                                         sortBy,
                                         out DateTimeOffset publishedAt,
                                         out decimal price,
                                         out string? name);

        if (cursor.V != Version || !sortMatches || !directionMatches || !valueParsed)
            throw new InvalidCursorException();

        return new ParsedCursor(publishedAt, price, name, cursor.Id);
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


    private sealed record Cursor(int V,
                                 string? SortBy,
                                 string? Direction,
                                 string? Value,
                                 int Id);


    public readonly record struct ParsedCursor(DateTimeOffset PublishedAt,
                                               decimal Price,
                                               string? Name,
                                               int Id);
}
