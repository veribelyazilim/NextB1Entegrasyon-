using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace NextB1Entegrasyon_ZIRHLI.Firmalar.Dtos;

public class FirmaOlusturDto
{
    /// <summary>Firmanın kullanıcı adı (client_id), örn. uk_website.</summary>
    [Required]
    [StringLength(100, MinimumLength = 3)]
    [RegularExpression("^[A-Za-z0-9_.-]+$", ErrorMessage = "Sadece harf, rakam, '_', '.', '-' kullanılabilir.")]
    public string ClientId { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string Ad { get; set; } = string.Empty;

    /// <summary>Firmanın şifresi (client_secret). Boş bırakılırsa güçlü bir şifre otomatik üretilir.</summary>
    [StringLength(200, MinimumLength = 12, ErrorMessage = "Şifre en az 12 karakter olmalı.")]
    public string? ClientSecret { get; set; }
}

public class FirmaDto
{
    public string ClientId { get; set; } = string.Empty;
    public string? Ad { get; set; }
    public List<string> Yetkiler { get; set; } = new();
}

/// <summary>Secret sadece oluşturma/yenileme yanıtında bir kez döner; bizde düz hali saklanmaz.</summary>
public class FirmaSecretDto
{
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
}

public class FirmaYetkiAyarlaDto
{
    [Required]
    public string ClientId { get; set; } = string.Empty;

    /// <summary>Firmanın sahip olacağı yetkilerin tamamı; listede olmayanlar kaldırılır.</summary>
    public List<string> Yetkiler { get; set; } = new();
}

public class YetkiTanimDto
{
    public string Ad { get; set; } = string.Empty;
    public string? GorunenAd { get; set; }
}
