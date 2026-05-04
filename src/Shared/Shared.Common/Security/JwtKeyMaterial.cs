using System.Security.Cryptography;
using System.Text;

namespace Shared.Common.Security;

/// <summary>
/// Derives fixed-length signing material from a configured secret. IdentityModel may require key material
/// strictly larger than 256 bits for HS256; a SHA-512 hash satisfies that for any non-empty secret.
/// </summary>
public static class JwtKeyMaterial
{
    public static byte[] DeriveSymmetricKeyBytes(string secret)
        => SHA512.HashData(Encoding.UTF8.GetBytes(secret));
}
