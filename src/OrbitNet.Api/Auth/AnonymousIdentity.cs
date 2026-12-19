using System.Buffers.Text;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using OrbitNet.Api.Limits;

namespace OrbitNet.Api.Auth;

/// <summary>
/// Girişsiz tarayıcının kimliği: imzalı çerezdeki rastgele kimlik ve IP özeti.
/// Çerez silinse bile IP özeti limitin atlatılmasını zorlaştırır.
/// </summary>
internal sealed class AnonymousIdentity(IOptions<LimitsOptions> options)
{
    public const string CookieName = "orbitnet_anon";

    private static readonly TimeSpan CookieLifetime = TimeSpan.FromDays(365);

    private readonly byte[] _key = Encoding.UTF8.GetBytes(
        options.Value.Secret ?? throw new InvalidOperationException("Limits:Secret ayarlanmamış."));

    /// <summary>Çerez yoksa ya da imzası geçersizse null.</summary>
    public Guid? Read(HttpContext http)
    {
        if (!http.Request.Cookies.TryGetValue(CookieName, out var value))
        {
            return null;
        }

        var parts = value.Split('.');
        if (parts.Length != 2
            || !Guid.TryParseExact(parts[0], "N", out var id)
            || !Base64Url.IsValid(parts[1]))
        {
            return null;
        }

        return CryptographicOperations.FixedTimeEquals(Base64Url.DecodeFromChars(parts[1]), Sign(id)) ? id : null;
    }

    /// <summary>Kimlik yoksa üretir ve yanıta çerez olarak ekler.</summary>
    public Guid GetOrCreate(HttpContext http)
    {
        if (Read(http) is { } existing)
        {
            return existing;
        }

        // Aynı istekte ikinci çağrı, az önce eklenen çerezin kimliğini kullanmalı.
        if (http.Items[CookieName] is Guid issued)
        {
            return issued;
        }

        var id = Guid.NewGuid();
        http.Items[CookieName] = id;
        http.Response.Cookies.Append(
            CookieName,
            $"{id:N}.{Base64Url.EncodeToString(Sign(id))}",
            new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Lax,
                Secure = http.Request.IsHttps,
                MaxAge = CookieLifetime,
                IsEssential = true,
            });
        return id;
    }

    /// <summary>IP adresinin gizli tuzlu SHA-256 özeti; adresin kendisi saklanmaz.</summary>
    public string IpHash(HttpContext http)
    {
        var ip = http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return Convert.ToHexStringLower(HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes("ip:" + ip)));
    }

    private byte[] Sign(Guid id) =>
        HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes("anon:" + id.ToString("N", CultureInfo.InvariantCulture)));
}
