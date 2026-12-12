using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Auth.Dto
{
    public record AuthResponse
    {
        public string? Token { get; init; }
        public Guid UserId { get; init; }
        public string? Username { get; init; }
        public string? Email { get; init; }
        public string? Role { get; init; }
        public string RefreshToken { get; set; } = string.Empty;
    }
}
