using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Application.Features.Auth.Dto
{
    public record RegisterRequest
    {
        [Required]
        public string? Username { get; init; }
        [Required]
        public string? Email { get; init; }
        [Required]
        [MinLength(6)]
        public string? Password { get; init; }
        public string? Role { get; init; } = "Staff";
    }
}
