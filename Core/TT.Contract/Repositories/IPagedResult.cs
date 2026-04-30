namespace TT.Contract.Repositories
{
    public interface IPagedResult<T>
    {
        IReadOnlyList<T> Items { get; }
        int TotalCount { get; }
        int Page { get; }
        int PageSize { get; }
        int TotalPages { get; }
        bool HasPreviousPage { get; }
        bool HasNextPage { get; }
    }
}
