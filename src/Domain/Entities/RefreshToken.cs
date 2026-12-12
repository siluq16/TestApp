using Domain.Common;
using Domain.Exceptions;

namespace Domain.Entities
{
    public class RefreshToken : BaseEntity
    {
        public string Token { get; private set; } = string.Empty;
        public Guid UserId { get; private set; }
        public User? User { get; private set; }
        public DateTime ExpiresAt { get; private set; }
        public DateTime CreateAt { get; private set; }
        public bool IsRevoked { get; private set; }

        private RefreshToken()
        {
        }

        private RefreshToken(Guid id, string token, Guid userId, DateTime expiresAt)
            : base(id)
        {
            Token = token;
            UserId = userId;
            ExpiresAt = expiresAt;
            CreateAt = DateTime.UtcNow;
            IsRevoked = false;
        }

        public static RefreshToken Create(string token, Guid userId, DateTime expiresAt)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new DomainException("Refresh token không được để trống.");
            }

            if (userId == Guid.Empty)
            {
                throw new DomainException("UserId không hợp lệ.");
            }

            if (expiresAt <= DateTime.UtcNow)
            {
                throw new DomainException("Thời gian hết hạn của refresh token phải ở tương lai.");
            }

            return new RefreshToken(Guid.NewGuid(), token, userId, expiresAt);
        }

        public bool IsActive(DateTime utcNow)
        {
            return !IsRevoked && ExpiresAt > utcNow;
        }

        public void Revoke()
        {
            if (IsRevoked)
            {
                return;
            }

            IsRevoked = true;
        }
    }
}
