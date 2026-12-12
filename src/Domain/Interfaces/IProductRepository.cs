using Domain.Entities;

namespace Domain.Interfaces
{
    public interface IProductRepository
    {
        Task<List<Product>> GetAllAsync();
        Task<List<Product>> GetKeysetPageAsync(
            string? search,
            decimal? minPrice,
            decimal? maxPrice,
            DateTime? lastCreatedAt,
            Guid? lastId,
            int takeCount);
        IAsyncEnumerable<Product> StreamAllAsync();
        Task<Product?> GetByIdAsync(Guid id);
        Task<bool> ExistsBySkuAsync(string sku, Guid? excludeProductId = null);
        Task AddAsync(Product product);
        void Update(Product product);
    }
}
