using System.Security.Cryptography;
using System.Text;

namespace BinaYonetimSistemiAPI.Helpers
{
    public static class PasswordHasher
    {
        public static (byte[] hash, byte[] salt, int iterations) Hash(string password, int iterations = 150000)
        {
            using var rng = RandomNumberGenerator.Create();
            var salt = new byte[16];
            rng.GetBytes(salt);

            using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256);
            var hash = pbkdf2.GetBytes(64);

            return (hash, salt, iterations);
        }

        public static bool Verify(string password, byte[] salt, byte[] hash, int iterations)
        {
            using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256);
            var computed = pbkdf2.GetBytes(64);
            return CryptographicOperations.FixedTimeEquals(computed, hash);
        }
    }
}
