namespace FleetOS.Application.Common.Pagination;

public class PagedResult<T>
{
    public IReadOnlyCollection<T> Items { get; set; }
        = [];

    public int PageNumber { get; set; }

    public int PageSize { get; set; }

    public int TotalRecords { get; set; }

    public int TotalPages =>
        (int)Math.Ceiling(
            TotalRecords /
            (double)PageSize);
}
