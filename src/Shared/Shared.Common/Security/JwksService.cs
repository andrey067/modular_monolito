using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace Shared.Common.Security;

public interface IJwksService
{
    JsonWebKeySet GetJwks();
    SecurityKey GetSigningKey();
}

public class JwksService : IJwksService
{
    private readonly byte[] _signingKeyMaterial;
    private readonly string _kid;
    private readonly JsonWebKeySet? _cachedJwks;

    public JwksService(string securityKey)
    {
        _signingKeyMaterial = JwtKeyMaterial.DeriveSymmetricKeyBytes(securityKey);
        _kid = GenerateKid(_signingKeyMaterial);
        _cachedJwks = GenerateJwks();
    }

    private static string GenerateKid(byte[] signingKeyMaterial)
    {
        using var sha256 = SHA256.Create();
        var hash = sha256.ComputeHash(signingKeyMaterial);
        return Base64UrlEncoder.Encode(hash);
    }

    private JsonWebKeySet GenerateJwks()
    {
        var key = new SymmetricSecurityKey(_signingKeyMaterial);
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var symmetricKey = credentials.Key as SymmetricSecurityKey;
        var keyBytes = symmetricKey?.Key ?? _signingKeyMaterial;
        var jwk = new JsonWebKey
        {
            Kty = "oct",
            Kid = _kid,
            Alg = "HS256",
            K = Base64UrlEncoder.Encode(keyBytes)
        };

        var jwks = new JsonWebKeySet();
        jwks.Keys.Add(jwk);
        return jwks;
    }

    public JsonWebKeySet GetJwks()
    {
        return _cachedJwks ?? GenerateJwks();
    }

    public SecurityKey GetSigningKey()
    {
        return new SymmetricSecurityKey(_signingKeyMaterial);
    }
}