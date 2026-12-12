using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Common.Interfaces.Auth
{
    public interface IPasswordHasher
    {
        string Hash(string password);
        bool Verify(string password, string passwordHash);
    }
}
