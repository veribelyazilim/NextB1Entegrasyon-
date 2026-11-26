#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace NextB1Entegrasyon_ZIRHLI.Swagger;

/// <summary>
/// appsettings.json'daki "Swagger" bölümünün karşılığı.
/// Swagger arayüzünün yolu, kapalı/açık olması ve token ile korunması buradan yönetilir.
/// </summary>
public class MySwaggerOptions
{
    public const string SectionName = "Swagger";

    /// <summary>Token'ın saklandığı çerezin adı.</summary>
    public string CookieName { get; set; } = "__auth_token";

    /// <summary>Token istenecek ek yollar. Boş bırakılırsa yalnızca <see cref="RoutePrefix"/> korunur.</summary>
    public List<string>? ProtectedPaths { get; set; }

    public int CookieExpirationHours { get; set; } = 8;

    /// <summary>Swagger arayüzünün yolu. Varsayılan: swagger</summary>
    public string RoutePrefix { get; set; } = "swagger";

    /// <summary>Token giriş formunun yolu.</summary>
    public string TokenInputPath { get; set; } = "auth/swagger";

    public string DocumentTitle { get; set; } = "NextB1Entegrasyon ZIRHLI API";

    /// <summary>false ise Swagger yolları 404 döner — üretimde kapatmak için.</summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Boş bırakılırsa "admin" varsayılır. Token'da bu rollerden en az biri yoksa erişim reddedilir.
    /// </summary>
    public List<string>? AllowedRoles { get; set; }

    // =========================
    // Normalize helpers — başındaki / olsun ya da olmasın doğru çalışır
    // =========================

    /// <summary>/swagger</summary>
    public string NormalizedRoutePrefix => "/" + RoutePrefix.TrimStart('/');

    /// <summary>/auth/swagger</summary>
    public string NormalizedTokenInputPath => "/" + TokenInputPath.TrimStart('/');

    /// <summary>swagger (başında / yok) — UseAbpSwaggerUI RoutePrefix için</summary>
    public string RoutePrefixWithoutLeadingSlash => RoutePrefix.TrimStart('/');

    /// <summary>Her zaman / ile başlayan, tekrarsız korumalı yol listesi.</summary>
    public IEnumerable<string> NormalizedProtectedPaths =>
        ProtectedPaths == null
            ? new[] { NormalizedRoutePrefix }
            : ProtectedPaths.Distinct().Select(p => "/" + p.Trim('/')).ToArray();
}
