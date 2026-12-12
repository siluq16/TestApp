using Domain.Entities;

namespace Domain.Interfaces
{
    public interface IProductRepository
    {
        Task<List<Product>> GetAllAsync();
        Task<Product?> GetByIdAsync(Guid id);
        Task<bool> ExistsBySkuAsync(string sku, Guid? excludeProductId = null);
        Task AddAsync(Product product);
        void Update(Product product);
    }
}
