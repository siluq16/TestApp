using Application.Common.Interfaces.Auth;
using System;
using System.Collections.Generic;
using System.Text;

namespace Infrastructure.Services.Auth
{
    internal class PasswordHasher : IPasswordHasher
    {
        public string Hash(string password)
        {
            string passwordHash = BCrypt.Net.BCrypt.HashPassword(password);
            return passwordHash;
        }

        public bool Verify(string password, string passwordHash)
        {
            return BCrypt.Net.BCrypt.Verify(password, passwordHash);
        }
    }
}
