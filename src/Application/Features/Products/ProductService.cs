using Application.Common.Interfaces.Products;
using Application.Features.Products.Dto;
using Domain.Entities;
using Domain.Exceptions;
using Domain.Interfaces;

namespace Application.Features.Products
{
    public class ProductService : IProductService
    {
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
            return products.Select(p => new ProductDto
            {
                id = p.Id,
                sku = p.Sku,
                name = p.Name,
                description = p.Description,
                quantity = p.Quantity,
                price = p.Price
            }).ToList();
        }

        public async Task<ProductDto> GetProductByIdAsync(Guid id)
        {
            var product = await _productRepository.GetByIdAsync(id);
            if (product == null)
            {
                throw new NotFoundException(nameof(Product), id);
            }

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
