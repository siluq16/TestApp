using Application.Common.Interfaces.Products;
using Application.Common.Models;
using Application.Features.Products.Dto;
using Domain.Entities;
using Domain.Exceptions;
using Domain.Interfaces;

namespace Application.Features.Products
{
    public class ProductService : IProductService
    {
        private const int MaxPageSize = 100;

        private readonly IProductRepository _productRepository;
        private readonly IUnitOfWork _unitOfWork;

        public ProductService(IProductRepository productRepository, IUnitOfWork unitOfWork)
        {
            _productRepository = productRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<List<ProductDto>> GetAllProductsAsync()
        {
            var products = await _productRepository.GetAllAsync();
            return products.Select(MapToDto).ToList();
        }

        public async Task<KeysetPagedResult<ProductDto>> GetProductsPagedAsync(ProductQueryParameters parameters)
        {
            var pageSize = parameters.PageSize;
            if (pageSize < 1)
            {
                pageSize = 20;
            }
            else if (pageSize > MaxPageSize)
            {
                pageSize = MaxPageSize;
            }

            // Kỹ thuật Take(pageSize + 1): không cần chạy SELECT COUNT(*) quét cả triệu dòng
            var products = await _productRepository.GetKeysetPageAsync(
                parameters.Search,
                parameters.MinPrice,
                parameters.MaxPrice,
                parameters.LastCreatedAt,
                parameters.LastId,
                pageSize + 1);

            var hasNextPage = products.Count > pageSize;
            if (hasNextPage)
            {
                products.RemoveAt(products.Count - 1);
            }

            var lastItem = products.LastOrDefault();

            return new KeysetPagedResult<ProductDto>
            {
                Items = products.Select(MapToDto).ToList(),
                PageSize = pageSize,
                HasNextPage = hasNextPage,
                NextCreatedAt = hasNextPage && lastItem != null ? lastItem.CreateAt : null,
                NextId = hasNextPage && lastItem != null ? lastItem.Id : null
            };
        }

        public async Task<ProductDto> GetProductByIdAsync(Guid id)
        {
            var product = await _productRepository.GetByIdAsync(id);
            if (product == null)
            {
                throw new NotFoundException(nameof(Product), id);
            }

            return MapToDto(product);
        }

        public async Task<ProductDto> CreateProductAsync(CreateProductRequest request)
        {
            var product = Product.Create(
                request.Sku,
                request.Name,
                request.Description,
                request.Quantity,
                request.Price);

            if (await _productRepository.ExistsBySkuAsync(product.Sku))
            {
                throw new ConflictException($"Sản phẩm với mã SKU '{product.Sku}' đã tồn tại.");
            }

            await _productRepository.AddAsync(product);
            await _unitOfWork.SaveChangesAsync();

            return MapToDto(product);
        }

        public async Task<ProductDto> UpdateProductAsync(Guid id, CreateProductRequest request)
        {
            var product = await _productRepository.GetByIdAsync(id);
            if (product == null)
            {
                throw new NotFoundException(nameof(Product), id);
            }

            product.Update(request.Sku, request.Name, request.Description, request.Quantity, request.Price);

            if (await _productRepository.ExistsBySkuAsync(product.Sku, product.Id))
            {
                throw new ConflictException($"Sản phẩm với mã SKU '{product.Sku}' đã tồn tại.");
            }

            _productRepository.Update(product);
            await _unitOfWork.SaveChangesAsync();

            return MapToDto(product);
        }

        private static ProductDto MapToDto(Product product)
        {
            return new ProductDto
            {
                id = product.Id,
                sku = product.Sku,
                name = product.Name,
                description = product.Description,
                quantity = product.Quantity,
                price = product.Price
            };
        }
    }
}
