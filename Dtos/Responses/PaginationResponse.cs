namespace PeShop.Dtos.Responses
{
    public class PaginationResponse<T>
    {
        public List<T> Data { get; set; } = new List<T>();
        public int CurrentPage { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
        public bool HasNextPage { get; set; }
        public bool HasPreviousPage { get; set; }
        public int NextPage { get; set; }
        public int PreviousPage { get; set; }
    }
}
