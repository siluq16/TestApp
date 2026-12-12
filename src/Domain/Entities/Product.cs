using Domain.Common;
using Domain.Events;
using Domain.Exceptions;

namespace Domain.Entities
{
    public class Product : AggregateRoot
    {
        public string Sku { get; private set; } = string.Empty;
        public string Name { get; private set; } = string.Empty;
        public string? Description { get; private set; }
        public int Quantity { get; private set; }
        public decimal Price { get; private set; }
        public DateTime CreateAt { get; private set; }
        public DateTime UpdateAt { get; private set; }

        private Product()
        {
        }

        private Product(Guid id, string sku, string name, string? description, int quantity, decimal price)
            : base(id)
        {
            Sku = sku;
            Name = name;
            Description = description;
            Quantity = quantity;
            Price = price;
            CreateAt = DateTime.UtcNow;
            UpdateAt = CreateAt;
        }

        public static Product Create(string? sku, string? name, string? description, int quantity, decimal price)
        {
            var normalizedSku = ValidateSku(sku);
            var normalizedName = ValidateName(name);
            ValidateDescription(description);
            ValidateQuantity(quantity);
            ValidatePrice(price);

            var product = new Product(
                Guid.NewGuid(),
                normalizedSku,
                normalizedName,
                description?.Trim(),
                quantity,
                price);

            product.RaiseDomainEvent(new ProductCreatedDomainEvent(
                product.Id,
                product.Sku,
                product.Name,
                DateTime.UtcNow));

            return product;
        }

        public void Update(string? sku, string? name, string? description, int quantity, decimal price)
        {
            Sku = ValidateSku(sku);
            Name = ValidateName(name);
            ValidateDescription(description);
            ValidateQuantity(quantity);
            ValidatePrice(price);

            Description = description?.Trim();
            Quantity = quantity;
            Price = price;
            UpdateAt = DateTime.UtcNow;
        }

        public void AdjustStock(int delta)
        {
            var newQuantity = Quantity + delta;
            if (newQuantity < 0)
            {
                throw new DomainException("Số lượng tồn kho không thể nhỏ hơn 0.");
            }

            Quantity = newQuantity;
            UpdateAt = DateTime.UtcNow;
        }

        private static string ValidateSku(string? sku)
        {
            if (string.IsNullOrWhiteSpace(sku))
            {
                throw new DomainException("Mã SKU không được để trống.");
            }

            var trimmed = sku.Trim();
            if (trimmed.Length > 50)
            {
                throw new DomainException("Mã SKU không được vượt quá 50 ký tự.");
            }

            return trimmed;
        }

        private static string ValidateName(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new DomainException("Tên sản phẩm không được để trống.");
            }

            var trimmed = name.Trim();
            if (trimmed.Length > 100)
            {
                throw new DomainException("Tên sản phẩm không được vượt quá 100 ký tự.");
            }

            return trimmed;
        }

        private static void ValidateDescription(string? description)
        {
            if (description != null && description.Length > 500)
            {
                throw new DomainException("Mô tả sản phẩm không được vượt quá 500 ký tự.");
            }
        }

        private static void ValidateQuantity(int quantity)
        {
            if (quantity < 0)
            {
                throw new DomainException("Số lượng sản phẩm không được âm.");
            }
        }

        private static void ValidatePrice(decimal price)
        {
            if (price < 0)
            {
                throw new DomainException("Giá sản phẩm không được âm.");
            }
        }
    }
}
