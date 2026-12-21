namespace SportConnect.Application.DTOs.Common;

public static class PagedResponse
{
    public static (int Page, int PageSize) Normalize(int page, int pageSize, int defaultPageSize = 20, int maxPageSize = 100)
    {
        var normalizedPage = page < 1 ? 1 : page;
        var normalizedPageSize = pageSize < 1 || pageSize > maxPageSize ? defaultPageSize : pageSize;
        return (normalizedPage, normalizedPageSize);
    }

    public static PagedResponse<T> Create<T>(IEnumerable<T> items, int totalCount, int page, int pageSize) =>
        new()
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            TotalPages = pageSize > 0 ? (int)Math.Ceiling((double)totalCount / pageSize) : 0
        };
}

public class PagedResponse<T>
{
    public IEnumerable<T> Items { get; init; } = [];
    public int TotalCount { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalPages { get; init; }
}
