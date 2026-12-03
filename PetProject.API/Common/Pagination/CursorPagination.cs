using Microsoft.EntityFrameworkCore;

namespace PetProject.API.Common.Pagination;

public static class CursorPagination
{
    public const int DefaultLimit = 20;
    public const int MaxLimit = 100;


    public static async Task<CursorPage<T>> ToCursorPageAsync<T>(this IQueryable<T> query,
                                                                 int limit,
                                                                 Func<T, string> nextCursorSelector,
                                                                 CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);

        List<T> items = await query.Take(limit + 1).ToListAsync(cancellationToken);

        bool hasMore = items.Count > limit;

        if (hasMore)
            items.RemoveAt(limit);

        string? nextCursor = hasMore ? nextCursorSelector(items[^1]) : null;

        return new CursorPage<T>(items, nextCursor, hasMore);
    }
}
