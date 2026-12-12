using Domain.Common;
using Domain.Exceptions;

namespace Domain.Entities
{
    public class User : AggregateRoot
    {
        public const string DefaultRole = "Staff";

        public string Username { get; private set; } = string.Empty;
        public string Email { get; private set; } = string.Empty;
        public string PasswordHash { get; private set; } = string.Empty;
        public string Role { get; private set; } = DefaultRole;
        public DateTime CreatedAt { get; private set; }
        public DateTime UpdatedAt { get; private set; }

        private User()
        {
        }

        private User(Guid id, string username, string email, string passwordHash, string role)
            : base(id)
        {
            Username = username;
            Email = email;
            PasswordHash = passwordHash;
            Role = role;
            CreatedAt = DateTime.UtcNow;
            UpdatedAt = CreatedAt;
        }

        public static User Create(string? username, string? email, string? passwordHash, string? role = null)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                throw new DomainException("Username không được để trống.");
            }

            var normalizedUsername = username.Trim();
            if (normalizedUsername.Length > 50)
            {
                throw new DomainException("Username không được vượt quá 50 ký tự.");
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                throw new DomainException("Email không được để trống.");
            }

            var normalizedEmail = email.Trim();
            if (normalizedEmail.Length > 100 || !normalizedEmail.Contains('@'))
            {
                throw new DomainException("Email không hợp lệ.");
            }

            if (string.IsNullOrWhiteSpace(passwordHash))
            {
                throw new DomainException("PasswordHash không được để trống.");
            }

            var normalizedRole = string.IsNullOrWhiteSpace(role) ? DefaultRole : role.Trim();
            if (normalizedRole.Length > 20)
            {
                throw new DomainException("Role không được vượt quá 20 ký tự.");
            }

            return new User(Guid.NewGuid(), normalizedUsername, normalizedEmail, passwordHash, normalizedRole);
        }

        public void ChangeRole(string role)
        {
            if (string.IsNullOrWhiteSpace(role) || role.Trim().Length > 20)
            {
                throw new DomainException("Role không hợp lệ.");
            }

            Role = role.Trim();
            UpdatedAt = DateTime.UtcNow;
        }
    }
}
