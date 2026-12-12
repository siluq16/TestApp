using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Auth.Dto
{
    public record LoginRequest
    {
        public string? Username { get; init; }
        public string? Password { get; init; }
    }
}
