using Application.Features.Products.Dto;

namespace Application.Common.Interfaces.Products
{
    public interface IProductService
    {
        Task<List<ProductDto>> GetAllProductsAsync();
        Task<ProductDto> GetProductByIdAsync(Guid id);
        Task<ProductDto> CreateProductAsync(CreateProductRequest request);
        Task<ProductDto> UpdateProductAsync(Guid id, CreateProductRequest request);
    }
}
