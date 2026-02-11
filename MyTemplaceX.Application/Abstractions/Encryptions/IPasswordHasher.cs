namespace MyTemplaceX.Application.Abstractions.Encryptions
{
    public interface IPasswordHasher
    {
        bool Verify(string plainTextPassword, string passwordHash);
        string Hash(string plainTextPassword, int workFactor);
    }
}
