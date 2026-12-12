using Application.Common.Models;
using Application.Features.Products.Dto;

namespace Application.Common.Interfaces.Products
{
    public interface IProductService
    {
        Task<List<ProductDto>> GetAllProductsAsync();
        Task<KeysetPagedResult<ProductDto>> GetProductsPagedAsync(ProductQueryParameters parameters);
        Task<ProductDto> GetProductByIdAsync(Guid id);
        Task<ProductDto> CreateProductAsync(CreateProductRequest request);
        Task<ProductDto> UpdateProductAsync(Guid id, CreateProductRequest request);
    }
}
