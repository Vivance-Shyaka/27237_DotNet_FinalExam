using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using WLAMS.Models;

namespace WLAMS.Data
{
    public static class Helpers
    {
        // Same result as SHA2('text', 256) in the SQL script
        public static string Hash(string password)
        {
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(bytes).ToLower();
        }

        public static int GetUserId(this ClaimsPrincipal user)
        {
            return int.Parse(user.FindFirst(ClaimTypes.NameIdentifier).Value);
        }

    }
}
