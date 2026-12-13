namespace Library.Backend.Models;

public class PagedResult<T>
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalItems { get; set; }
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalItems / (double)PageSize);
    public List<T> Items { get; set; } = new();

    public static PagedResult<T> Create(IEnumerable<T> items, int page, int pageSize, int total)
        => new() { Items = items.ToList(), Page = page, PageSize = pageSize, TotalItems = total };
}