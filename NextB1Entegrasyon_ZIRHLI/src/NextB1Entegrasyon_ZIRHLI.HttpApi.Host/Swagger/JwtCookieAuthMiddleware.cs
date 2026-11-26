#nullable enable
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace NextB1Entegrasyon_ZIRHLI.Swagger;

/// <summary>
/// Swagger arayüzünü JWT ile korur:
/// /swagger'a çerezsiz gelen istek token giriş formuna yönlendirilir,
/// geçerli token çereze yazılır ve sonraki isteklere Authorization başlığı olarak enjekte edilir.
/// UseAuthentication'dan ÖNCE çalışmalıdır.
/// </summary>
public class JwtCookieAuthMiddleware : IMiddleware, ITransientDependency
{
    private readonly MySwaggerOptions _options;
    private readonly SwaggerTokenValidator _tokenValidator;
    private readonly ILogger<JwtCookieAuthMiddleware> _logger;

    private readonly string _routePrefix;    // /swagger
    private readonly string _tokenInputPath; // /auth/swagger

    public JwtCookieAuthMiddleware(
        IOptions<MySwaggerOptions> options,
        SwaggerTokenValidator tokenValidator,
        ILogger<JwtCookieAuthMiddleware> logger)
    {
        _options = options.Value;
        _tokenValidator = tokenValidator;
        _logger = logger;

        _routePrefix = _options.NormalizedRoutePrefix;
        _tokenInputPath = _options.NormalizedTokenInputPath;
    }

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var path = context.Request.Path.Value ?? "";

        // 1. Swagger tamamen kapalıysa /swagger → 404
        if (!_options.IsEnabled &&
            path.StartsWith(_routePrefix, StringComparison.OrdinalIgnoreCase))
        {
            // Sessiz 404 vermiyoruz: ABP'nin UseErrorPage'i bunu /Error?httpStatusCode=404
            // yönlendirmesine çevirdiği için ekranda "rota yok" hatasından ayırt edilemiyor
            // ve yapılandırma kaynaklı kapatma, kod hatası gibi görünüyor.
            _logger.LogWarning(
                "Swagger kapalı (Swagger:IsEnabled=false) — {Path} için 404 döndürüldü.", path);

            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        var isSwaggerPath =
            path.StartsWith(_routePrefix, StringComparison.OrdinalIgnoreCase) ||
            _options.NormalizedProtectedPaths.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase));
        var isTokenPath = path.Equals(_tokenInputPath, StringComparison.OrdinalIgnoreCase);

        // 2. Korumalı alan değilse dokunmadan geç
        if (!isSwaggerPath && !isTokenPath)
        {
            await next(context);
            return;
        }

        // 3. GET /auth/swagger → login formunu göster
        if (isTokenPath && HttpMethods.IsGet(context.Request.Method))
        {
            // Yönlendirmeyle gelen hedefi koru; aksi hâlde derin bağlantıyla gelen
            // kullanıcı giriş sonrası istediği sayfaya değil Swagger köküne düşer.
            await RenderLogin(context, GuvenliDonusYolu(context.Request.Query["returnUrl"]), null);
            return;
        }

        // 4. POST /auth/swagger → token doğrula, çereze yaz
        if (isTokenPath && HttpMethods.IsPost(context.Request.Method))
        {
            await HandleLoginAsync(context);
            return;
        }

        // 5. /swagger/** → çerez var mı?
        var token = context.Request.Cookies[_options.CookieName];

        if (string.IsNullOrWhiteSpace(token))
        {
            var loginUrl = _tokenInputPath + "?returnUrl=" + Uri.EscapeDataString(path);
            context.Response.Redirect(loginUrl);
            return;
        }

        // 6. Token hâlâ geçerli mi?
        if (!_tokenValidator.TryValidate(context, token))
        {
            _logger.LogWarning("Geçersiz/süresi dolmuş token — Swagger erişimi reddedildi: {Path}", path);
            context.Response.Cookies.Delete(_options.CookieName);
            context.Response.Redirect(_tokenInputPath + "?returnUrl=" + Uri.EscapeDataString(path));
            return;
        }

        // 7. Geçerli → Authorization başlığı enjekte edildi, devam et
        context.Request.Headers["Authorization"] = "Bearer " + token;
        await next(context);
    }

    // =========================
    // LOGIN HANDLER
    // =========================
    private async Task HandleLoginAsync(HttpContext context)
    {
        var form = await context.Request.ReadFormAsync();
        var token = form["token"].ToString().Trim();
        var returnUrl = form["returnUrl"].ToString();

        if (string.IsNullOrWhiteSpace(returnUrl))
        {
            returnUrl = context.Request.Query["returnUrl"].ToString();
        }

        returnUrl = GuvenliDonusYolu(returnUrl);

        var result = _tokenValidator.Validate(context, token);
        if (!result.Success)
        {
            await RenderLogin(context, returnUrl, result.ErrorMessage);
            return;
        }

        context.Response.Cookies.Append(
            _options.CookieName, token,
            new CookieOptions
            {
                HttpOnly = false,
                Secure = context.Request.IsHttps,
                SameSite = SameSiteMode.Strict,
                Expires = DateTimeOffset.UtcNow.AddHours(_options.CookieExpirationHours)
            });

        context.Response.Redirect(returnUrl);
    }

    /// <summary>
    /// Açık yönlendirmeyi (open redirect) engeller: yalnızca site içi göreli yollar
    /// kabul edilir. "//baska-site.com" gibi protokol-göreli adresler reddedilir.
    /// </summary>
    private string GuvenliDonusYolu(string? aday)
    {
        if (string.IsNullOrWhiteSpace(aday) ||
            !aday.StartsWith("/") ||
            aday.StartsWith("//"))
        {
            return _routePrefix;
        }

        return aday;
    }

    // =========================
    // CSS
    // =========================
    private const string Css = @"
*, *::before, *::after { box-sizing: border-box; }
body {
    font-family: 'Segoe UI', Tahoma, sans-serif;
    background: linear-gradient(135deg, #0b1220, #111827);
    color: #e5e7eb;
    display: flex;
    justify-content: center;
    align-items: center;
    min-height: 100vh;
    margin: 0;
}
.card {
    background: rgba(17, 24, 39, 0.92);
    backdrop-filter: blur(12px);
    border: 1px solid rgba(255,255,255,0.08);
    padding: 36px 32px;
    border-radius: 16px;
    width: 100%;
    max-width: 440px;
    box-shadow: 0 20px 60px rgba(0,0,0,0.6);
}
h2 { font-size: 20px; margin: 0 0 6px; color: #f3f4f6; }
.subtitle { font-size: 13px; color: #9ca3af; margin: 0 0 20px; }
label { display: block; font-size: 13px; color: #d1d5db; margin-bottom: 6px; }
textarea {
    width: 100%; height: 130px; padding: 12px;
    border-radius: 10px; border: 1px solid #374151;
    background: #0f172a; color: #e5e7eb;
    font-family: monospace; font-size: 13px;
    resize: vertical; outline: none;
    transition: border-color .2s, box-shadow .2s;
}
textarea:focus {
    border-color: #6366f1;
    box-shadow: 0 0 0 3px rgba(99,102,241,0.25);
}
button {
    width: 100%; padding: 12px; margin-top: 14px;
    background: linear-gradient(135deg, #4f46e5, #6366f1);
    color: white; border: none; cursor: pointer;
    border-radius: 10px; font-size: 15px; font-weight: 600;
    transition: background .2s, transform .15s, box-shadow .2s;
}
button:hover {
    transform: translateY(-1px);
    background: linear-gradient(135deg, #4338ca, #4f46e5);
    box-shadow: 0 10px 20px rgba(79,70,229,0.3);
}
button:active { transform: scale(0.98); }
.error {
    background: rgba(239,68,68,0.10);
    border: 1px solid rgba(239,68,68,0.35);
    color: #fca5a5; padding: 10px 14px;
    border-radius: 10px; margin-bottom: 14px; font-size: 13px;
}";

    // =========================
    // LOGIN UI
    // =========================
    private async Task RenderLogin(HttpContext context, string returnUrl, string? error)
    {
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.StatusCode = StatusCodes.Status200OK;

        var errorHtml = string.IsNullOrEmpty(error)
            ? ""
            : $"<div class=\"error\">⚠️ {System.Net.WebUtility.HtmlEncode(error)}</div>";
        var safeReturn = System.Net.WebUtility.HtmlEncode(returnUrl ?? _routePrefix);
        var safeTitle = System.Net.WebUtility.HtmlEncode(_options.DocumentTitle ?? "Swagger");

        var html = $@"<!DOCTYPE html>
<html lang=""tr"">
<head>
<meta charset=""utf-8""/>
<meta name=""viewport"" content=""width=device-width,initial-scale=1""/>
<title>{safeTitle}</title>
<style>{Css}</style>
</head>
<body>
<div class=""card"">
    <h2>🔐 Erişim İçin;</h2>
    <p class=""subtitle"">Geçerli bir JWT token giriniz.</p>
    {errorHtml}
    <form method=""post"" action=""{_tokenInputPath}"" autocomplete=""off"">
        <input type=""hidden"" name=""returnUrl"" value=""{safeReturn}""/>
        <label for=""token"">JWT Token</label>
        <textarea id=""token"" name=""token""
            placeholder=""eyJhbGciOiJSUzI1NiIs...""
            spellcheck=""false""></textarea>
        <button type=""submit"">Giriş Yap →</button>
    </form>
</div>
</body>
</html>";

        await context.Response.WriteAsync(html);
    }
}

public static class JwtCookieAuthExtensions
{
    /// <summary>Swagger koruma middleware'ini pipeline'a ekler. UseAuthentication'dan ÖNCE çağrılmalı.</summary>
    public static IApplicationBuilder UseJwtCookieAuth(this IApplicationBuilder app)
    {
        return app.UseMiddleware<JwtCookieAuthMiddleware>();
    }
}
