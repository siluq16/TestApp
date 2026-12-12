namespace Application.Common.Models
{
    public class KeysetPagedResult<T>
    {
        public List<T> Items { get; set; } = new List<T>();
        public int PageSize { get; set; }
        public bool HasNextPage { get; set; }
        public DateTime? NextCreatedAt { get; set; }
        public Guid? NextId { get; set; }
    }
}
