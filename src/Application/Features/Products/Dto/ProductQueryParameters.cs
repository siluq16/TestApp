namespace Application.Features.Products.Dto
{
    public class ProductQueryParameters
    {
        public string? Search { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public int PageSize { get; set; } = 20;
        public DateTime? LastCreatedAt { get; set; }
        public Guid? LastId { get; set; }
    }
}
