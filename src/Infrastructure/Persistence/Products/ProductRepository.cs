using Domain.Entities;
using Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Products
{
    public class ProductRepository : IProductRepository
    {
        private readonly AppDbContext _dbContext;

        public ProductRepository(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<Product>> GetAllAsync()
        {
            return await _dbContext.Products.AsNoTracking().ToListAsync();
        }

        public async Task<List<Product>> GetKeysetPageAsync(
            string? search,
            decimal? minPrice,
            decimal? maxPrice,
            DateTime? lastCreatedAt,
            Guid? lastId,
            int takeCount)
        {
            var query = _dbContext.Products.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var keyword = search.Trim().ToLower();
                query = query.Where(p =>
                    p.Name.ToLower().Contains(keyword) ||
                    p.Sku.ToLower().Contains(keyword));
            }

            if (minPrice.HasValue)
            {
                query = query.Where(p => p.Price >= minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                query = query.Where(p => p.Price <= maxPrice.Value);
            }

            if (lastCreatedAt.HasValue && lastId.HasValue)
            {
                var cursorDate = DateTime.SpecifyKind(lastCreatedAt.Value, DateTimeKind.Utc);
                var cursorId = lastId.Value;

                query = query.Where(p =>
                    p.CreateAt < cursorDate ||
                    (p.CreateAt == cursorDate && p.Id.CompareTo(cursorId) < 0));
            }

            return await query
                .OrderByDescending(p => p.CreateAt)
                .ThenByDescending(p => p.Id)
                .Take(takeCount)
                .ToListAsync();
        }

        public IAsyncEnumerable<Product> StreamAllAsync()
        {
            return _dbContext.Products
                .AsNoTracking()
                .OrderByDescending(p => p.CreateAt)
                .ThenByDescending(p => p.Id)
                .AsAsyncEnumerable();
        }

        public async Task<Product?> GetByIdAsync(Guid id)
        {
            return await _dbContext.Products.FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<bool> ExistsBySkuAsync(string sku, Guid? excludeProductId = null)
        {
            var query = _dbContext.Products.AsNoTracking().Where(p => p.Sku == sku);
            if (excludeProductId.HasValue)
            {
                query = query.Where(p => p.Id != excludeProductId.Value);
            }

            return await query.AnyAsync();
        }

        public async Task AddAsync(Product product)
        {
            await _dbContext.Products.AddAsync(product);
        }

        public void Update(Product product)
        {
            _dbContext.Products.Update(product);
        }
    }
}
