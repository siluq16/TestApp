using Domain.Entities;
using Domain.Events;
using Domain.Exceptions;

namespace Domain.UnitTests.Entities;

public class ProductTests
{
    [Fact]
    public void Create_WithValidData_SetsPropertiesAndRaisesDomainEvent()
    {
        var product = Product.Create("  SP-001 ", "  Keychron K2 ", " Wireless ", 10, 1850000m);

        Assert.NotEqual(Guid.Empty, product.Id);
        Assert.Equal("SP-001", product.Sku);
        Assert.Equal("Keychron K2", product.Name);
        Assert.Equal("Wireless", product.Description);
        Assert.Equal(10, product.Quantity);
        Assert.Equal(1850000m, product.Price);
        Assert.Single(product.DomainEvents);
        Assert.IsType<ProductCreatedDomainEvent>(product.DomainEvents.First());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithInvalidSku_ThrowsDomainException(string? sku)
    {
        Assert.Throws<DomainException>(() => Product.Create(sku, "Product", null, 5, 100m));
    }

    [Fact]
    public void Create_WithNegativePrice_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => Product.Create("SP-001", "Product", null, 5, -1m));
    }

    [Fact]
    public void Create_WithNegativeQuantity_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => Product.Create("SP-001", "Product", null, -1, 100m));
    }

    [Fact]
    public void Update_WithValidData_UpdatesProperties()
    {
        var product = Product.Create("SP-001", "Old Name", "Old Desc", 5, 100m);

        product.Update("SP-002", "New Name", "New Desc", 20, 250m);

        Assert.Equal("SP-002", product.Sku);
        Assert.Equal("New Name", product.Name);
        Assert.Equal("New Desc", product.Description);
        Assert.Equal(20, product.Quantity);
        Assert.Equal(250m, product.Price);
    }

    [Fact]
    public void AdjustStock_WhenResultNegative_ThrowsDomainException()
    {
        var product = Product.Create("SP-001", "Product", null, 3, 100m);

        Assert.Throws<DomainException>(() => product.AdjustStock(-4));
    }
}
