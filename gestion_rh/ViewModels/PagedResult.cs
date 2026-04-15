namespace gestion_rh.ViewModels;

public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = [];
    public int CurrentPage { get; init; }
    public int TotalPages { get; init; }
    public int TotalItems { get; init; }

    public bool HasPreviousPage => CurrentPage > 1;
    public bool HasNextPage => CurrentPage < TotalPages;

    public static PagedResult<T> Create(IReadOnlyList<T> items, int totalItems, int currentPage, int pageSize)
    {
        var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
        return new PagedResult<T>
        {
            Items = items,
            TotalItems = totalItems,
            CurrentPage = currentPage,
            TotalPages = totalPages == 0 ? 1 : totalPages
        };
    }
}
