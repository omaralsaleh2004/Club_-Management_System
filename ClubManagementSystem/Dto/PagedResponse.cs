namespace ClubManagementSystem.Dto
{
    public class PagedResponse<T>
    {
        public List<T> Items { get; set; } = new();
        public int pageNumber { get; set; }

        public int pageSize { get; set; }

        public int totalCount { get; set; }

        public int TotalPages =>
            (int)Math.Ceiling((double)totalCount / pageSize);

        public bool HasPreviousPage => pageNumber > 1;

        public bool HasNextPage => pageNumber < TotalPages;

    }
}
