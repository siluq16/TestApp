using Domain.Entities;
using Domain.Exceptions;

namespace Domain.UnitTests.Entities;

public class RefreshTokenTests
{
    [Fact]
    public void Create_WithFutureExpiry_IsActiveUntilRevoked()
    {
        var now = DateTime.UtcNow;
        var token = RefreshToken.Create("token-value", Guid.NewGuid(), now.AddDays(7));

        Assert.True(token.IsActive(now));
        Assert.False(token.IsRevoked);

        token.Revoke();

        Assert.True(token.IsRevoked);
        Assert.False(token.IsActive(now));
    }

    [Fact]
    public void Create_WithPastExpiry_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            RefreshToken.Create("token-value", Guid.NewGuid(), DateTime.UtcNow.AddMinutes(-1)));
    }

    [Fact]
    public void IsActive_WhenExpired_ReturnsFalse()
    {
        var expiry = DateTime.UtcNow.AddMinutes(5);
        var token = RefreshToken.Create("token-value", Guid.NewGuid(), expiry);

        Assert.False(token.IsActive(expiry.AddSeconds(1)));
    }
}
