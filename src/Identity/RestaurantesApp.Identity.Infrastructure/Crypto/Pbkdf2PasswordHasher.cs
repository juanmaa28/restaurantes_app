using System.Security.Cryptography;
using System.Text;
using RestaurantesApp.Identity.Application.Abstractions;
using RestaurantesApp.Identity.Domain.ValueObjects;

namespace RestaurantesApp.Identity.Infrastructure.Crypto;

public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const int SaltBytes = 16;
    private const int HashBytes = 32;
    private const int Iterations = 100_000;

    public PasswordHash Hash(string plaintext)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltBytes);
        var hash = ComputeHash(plaintext, salt);
        var stored = $"pbkdf2-sha256:{Iterations}:{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
        return PasswordHash.Restore(stored);
    }

    public bool Verify(string plaintext, PasswordHash stored)
    {
        var parts = stored.Value.Split(':');
        if (parts.Length != 4 || parts[0] != "pbkdf2-sha256") return false;
        if (!int.TryParse(parts[1], out var iterations)) return false;

        try
        {
            var salt = Convert.FromBase64String(parts[2]);
            var expectedHash = Convert.FromBase64String(parts[3]);
            var actualHash = ComputeHash(plaintext, salt, iterations);
            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static byte[] ComputeHash(string plaintext, byte[] salt, int iterations = Iterations) =>
        Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(plaintext), salt, iterations, HashAlgorithmName.SHA256, HashBytes);
}
