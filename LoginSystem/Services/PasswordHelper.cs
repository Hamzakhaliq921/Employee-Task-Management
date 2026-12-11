using LoginSystem.Models;
using Microsoft.AspNetCore.Identity;

namespace LoginSystem.Services
{
    public static class PasswordHelper
    {
        private static readonly PasswordHasher<User> _hasher = new();

        public static string Hash(User user, string plainPassword)
            => _hasher.HashPassword(user, plainPassword);

        public static bool Verify(User user, string plainPassword)
        {
            if (string.IsNullOrEmpty(user.Password) || !IsHashed(user.Password))
                return false;

            var result = _hasher.VerifyHashedPassword(user, user.Password, plainPassword);
            return result != PasswordVerificationResult.Failed;
        }

        // Identity V3 hashes always start with "AQAAAA"
        public static bool IsHashed(string value)
            => !string.IsNullOrEmpty(value) && value.Length >= 80 && value.StartsWith("AQAAAA");
    }
}