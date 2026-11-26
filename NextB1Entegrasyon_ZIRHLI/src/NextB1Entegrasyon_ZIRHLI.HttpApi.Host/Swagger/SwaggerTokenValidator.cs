#nullable enable
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Server;
using OpenIddict.Validation;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace NextB1Entegrasyon_ZIRHLI.Swagger;

/// <summary>
/// Swagger'a giriş için verilen token'ı doğrular.
///
/// NextB1 token'ları OpenIddict tarafından üretilir; simetrik bir imza anahtarı YOKTUR
/// (ve token şifreli/JWE olabilir). Bu yüzden varsayılan doğrulama yolu uygulamanın
/// KENDİ kimlik doğrulama şemasıdır — token'ı elle ayrıştırmaya çalışmayız.
/// Yalnızca <c>Jwt:SecretKey</c> tanımlıysa simetrik HMAC doğrulaması yapılır
/// (dışarıdan üretilmiş servis token'larıyla uyum için bırakıldı).
/// </summary>
public class SwaggerTokenValidator
{
    private static readonly string[] RoleClaimKeys =
    {
        "role",
        "roles",
        ClaimTypes.Role,
        "http://schemas.microsoft.com/ws/2008/06/identity/claims/role"
    };

    private readonly IConfiguration _configuration;
    private readonly ILogger<SwaggerTokenValidator> _logger;
    private readonly MySwaggerOptions _options;
    // MapInboundClaims=false: "role" claim'i ClaimTypes.Role'a çevrilmesin, adlar birebir kalsın.
    private readonly JwtSecurityTokenHandler _tokenHandler = new() { MapInboundClaims = false };

    public SwaggerTokenValidator(
        IConfiguration configuration,
        IOptions<MySwaggerOptions> options,
        ILogger<SwaggerTokenValidator> logger)
    {
        _configuration = configuration;
        _options = options.Value;
        _logger = logger;

        if (_options.AllowedRoles == null || _options.AllowedRoles.Count < 1)
        {
            _options.AllowedRoles = new List<string> { "admin" };
        }
    }

    /// <summary>
    /// Token geçerli mi? (imza/süre — rol kontrolü YOK)
    /// </summary>
    public bool TryValidate(HttpContext context, string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        return ResolvePrincipal(context, token!) != null;
    }

    /// <summary>
    /// İmza/süre + rol kontrolünü birlikte yapar; hata mesajı kullanıcıya gösterilebilir.
    /// </summary>
    public SwaggerAuthResult Validate(HttpContext context, string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return SwaggerAuthResult.Fail("Token boş olamaz.");
        }

        var principal = ResolvePrincipal(context, token!);
        if (principal == null)
        {
            return SwaggerAuthResult.Fail("Token geçersiz veya süresi dolmuş.");
        }

        return ValidateRoles(principal);
    }

    // =========================
    // PRIVATE
    // =========================

    private ClaimsPrincipal? ResolvePrincipal(HttpContext context, string token)
    {
        var secretKey = _configuration["Jwt:SecretKey"];
        if (!string.IsNullOrWhiteSpace(secretKey))
        {
            return ValidateSymmetric(token, secretKey!);
        }

        return ValidateWithServerKeys(context, token);
    }

    /// <summary>
    /// Token'ı, uygulamanın OpenIddict sunucusunun KENDİ anahtarlarıyla doğrular.
    ///
    /// ⚠️ BURADA <c>HttpContext.AuthenticateAsync(...)</c> KULLANILAMAZ — iki ayrı sebeple:
    ///
    /// 1. Bu middleware, çerezdeki token'ı Authorization başlığına çevirebilmek için
    ///    <c>UseAuthentication()</c>'dan ÖNCE çalışır. O noktada OpenIddict'in doğrulama
    ///    bağlamı henüz kurulmamıştır ve çağrı InvalidOperationException fırlatır
    ///    ("the authentication middleware was not registered early enough").
    /// 2. Middleware'i sonraya almak da çözmez: kimlik doğrulama o istek için zaten
    ///    çalışmış ve sonucu handler'da önbelleğe alınmış olur (HandleAuthenticateOnceAsync),
    ///    dolayısıyla sonradan enjekte ettiğimiz başlık DİKKATE ALINMAZ.
    ///
    /// Şifreleme anahtarları da veriliyor; erişim token'ları ileride JWE'ye çevrilirse
    /// (OpenIddict'in DisableAccessTokenEncryption'ı kaldırılırsa) bu kod çalışmaya devam eder.
    ///
    /// SINIR: İmza + süre + hedef kitle denetlenir; token iptali (logout) denetlenmez.
    /// Swagger'a erişim kapısı için kabul edilebilir.
    /// </summary>
    private ClaimsPrincipal? ValidateWithServerKeys(HttpContext context, string token)
    {
        try
        {
            var sunucu = context.RequestServices
                .GetRequiredService<IOptionsMonitor<OpenIddictServerOptions>>().CurrentValue;

            var parametreler = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKeys = sunucu.SigningCredentials.Select(c => c.Key).ToList(),
                TokenDecryptionKeys = sunucu.EncryptionCredentials.Select(c => c.Key).ToList(),
                ValidateIssuer = false,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(5),
                RoleClaimType = "role"
            };

            // Kaynak sunucunun kabul ettiği audience varsa onu da zorunlu tut.
            var kabulEdilen = context.RequestServices
                .GetRequiredService<IOptionsMonitor<OpenIddictValidationOptions>>()
                .CurrentValue.Audiences;

            if (kabulEdilen != null && kabulEdilen.Count > 0)
            {
                parametreler.ValidateAudience = true;
                parametreler.ValidAudiences = kabulEdilen.ToList();
            }
            else
            {
                parametreler.ValidateAudience = false;
            }

            return _tokenHandler.ValidateToken(token, parametreler, out _);
        }
        catch (SecurityTokenExpiredException)
        {
            _logger.LogDebug("Swagger token süresi dolmuş.");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Swagger token doğrulanamadı.");
            return null;
        }
    }

    private ClaimsPrincipal? ValidateSymmetric(string token, string secretKey)
    {
        try
        {
            var validationParams = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
                ValidateLifetime = true,
                ValidateIssuer = false,
                ValidateAudience = false,
                ClockSkew = TimeSpan.FromMinutes(5)
            };

            return _tokenHandler.ValidateToken(token, validationParams, out _);
        }
        catch (SecurityTokenExpiredException)
        {
            _logger.LogDebug("Swagger token süresi dolmuş.");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Token doğrulama başarısız.");
            return null;
        }
    }

    private SwaggerAuthResult ValidateRoles(ClaimsPrincipal principal)
    {
        var allowedRoles = _options.AllowedRoles!.Distinct().ToList();
        if (!allowedRoles.Any())
        {
            return SwaggerAuthResult.Ok(); // rol kısıtı yok
        }

        var tokenRoles = principal.Claims
            .Where(c => RoleClaimKeys.Contains(c.Type, StringComparer.OrdinalIgnoreCase))
            .Select(c => c.Value)
            .Distinct()
            .ToList();

        if (!tokenRoles.Any())
        {
            _logger.LogWarning(
                "Swagger erişimi reddedildi — token'da rol claim'i yok. Gerekli roller: {Required}",
                string.Join(", ", allowedRoles));

            // Gerekli roller kullanıcıya değil, yalnızca loga yazılır.
            return SwaggerAuthResult.Fail("Bu token'da rol bilgisi bulunamadı.");
        }

        var hasRole = tokenRoles.Any(r => allowedRoles.Contains(r, StringComparer.OrdinalIgnoreCase));
        if (!hasRole)
        {
            _logger.LogWarning(
                "Swagger erişimi reddedildi — yetersiz rol. Token rolleri: [{Roles}], Gerekli: [{Required}]",
                string.Join(", ", tokenRoles),
                string.Join(", ", allowedRoles));

            return SwaggerAuthResult.Fail("Yetersiz yetki.");
        }

        return SwaggerAuthResult.Ok();
    }
}

/// <summary>Swagger giriş doğrulamasının sonucu.</summary>
public record SwaggerAuthResult(bool Success, string? ErrorMessage)
{
    public static SwaggerAuthResult Ok() => new(true, null);

    public static SwaggerAuthResult Fail(string message) => new(false, message);
}
