using Domain.Entities;
using Domain.Exceptions;

namespace Domain.UnitTests.Entities;

public class UserTests
{
    [Fact]
    public void Create_WithValidData_DefaultsToStaffRole()
    {
        var user = User.Create("admin01", "admin01@example.com", "hashed_pw");

        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Equal("admin01", user.Username);
        Assert.Equal("admin01@example.com", user.Email);
        Assert.Equal(User.DefaultRole, user.Role);
    }

    [Fact]
    public void Create_WithInvalidEmail_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => User.Create("admin01", "invalid-email", "hashed_pw"));
    }

    [Fact]
    public void ChangeRole_WithValidRole_UpdatesRole()
    {
        var user = User.Create("admin01", "admin01@example.com", "hashed_pw");

        user.ChangeRole("Admin");

        Assert.Equal("Admin", user.Role);
    }
}
