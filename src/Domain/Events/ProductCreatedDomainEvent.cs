using Domain.Common;

namespace Domain.Events
{
    public class ProductCreatedDomainEvent : IDomainEvent
    {
        public Guid ProductId { get; }
        public string Sku { get; }
        public string Name { get; }
        public DateTime OccurredOnUtc { get; }

        public ProductCreatedDomainEvent(Guid productId, string sku, string name, DateTime occurredOnUtc)
        {
            ProductId = productId;
            Sku = sku;
            Name = name;
            OccurredOnUtc = occurredOnUtc;
        }
    }
}
