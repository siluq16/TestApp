using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            builder.HasKey(e => e.Id);
            builder.HasIndex(e => e.Sku).IsUnique();
            builder.HasIndex(e => new { e.CreateAt, e.Id });
            builder.HasIndex(e => e.Price);

            builder.Property(e => e.Sku).IsRequired().HasMaxLength(50);
            builder.Property(e => e.Name).IsRequired().HasMaxLength(100);
            builder.Property(e => e.Description).HasMaxLength(500);
            builder.Property(e => e.Price).HasColumnType("decimal(18,2)");
            builder.Ignore(e => e.DomainEvents);
        }
    }
}
