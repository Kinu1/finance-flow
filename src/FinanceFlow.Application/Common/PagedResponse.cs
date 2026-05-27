namespace FinanceFlow.Application.Common;

public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalItems,
    int TotalPages)
{
    public static PagedResponse<T> Create(IEnumerable<T> source, int page, int pageSize)
    {
        var normalizedPage = page < 1 ? 1 : page;
        var normalizedPageSize = pageSize is < 1 or > 100 ? 20 : pageSize;
        var items = source.ToList();
        var totalItems = items.Count;
        var totalPages = (int)Math.Ceiling(totalItems / (double)normalizedPageSize);

        return new PagedResponse<T>(
            items.Skip((normalizedPage - 1) * normalizedPageSize).Take(normalizedPageSize).ToList(),
            normalizedPage,
            normalizedPageSize,
            totalItems,
            totalPages);
    }
}
