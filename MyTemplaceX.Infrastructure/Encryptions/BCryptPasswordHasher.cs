using MyTemplaceX.Application.Abstractions.Encryptions;

namespace MyTemplaceX.Infrastructure.Encryptions
{
    public sealed class BCryptPasswordHasher : IPasswordHasher
    {
        public bool Verify(string plainTextPassword, string passwordHash)
        {
            return BCrypt.Net.BCrypt.Verify(plainTextPassword, passwordHash);
        }

        public string Hash(string plainTextPassword, int workFactor)
        {
            return BCrypt.Net.BCrypt.HashPassword(plainTextPassword, workFactor);
        }
    }
}
