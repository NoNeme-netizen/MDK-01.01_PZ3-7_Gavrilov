using System;
using System.Security.Cryptography;
using System.Text;

namespace PZ3.Services
{
    public class Hash
    {
        // Порядок как в ПЗ5: сначала пароль, потом соль
        public static string HashPassword(string password, string salt)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] data = Encoding.UTF8.GetBytes(salt + password);
                byte[] result = sha.ComputeHash(data);

                return BitConverter.ToString(result).Replace("-", "").ToUpper();
            }
        }
    }
}