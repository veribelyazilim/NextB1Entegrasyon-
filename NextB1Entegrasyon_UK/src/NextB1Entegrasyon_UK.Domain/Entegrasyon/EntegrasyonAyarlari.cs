using System;
using System.Collections.Generic;

namespace NextB1Entegrasyon_UK.Entegrasyon;

/// <summary>appsettings.json "Entegrasyon" bölümü.</summary>
public class EntegrasyonAyarlari
{
    /// <summary>Anahtar: EntegrasyonOrtami adı (Canli, Test).</summary>
    public Dictionary<string, OrtamAyari> Ortamlar { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public OrtamAyari Getir(EntegrasyonOrtami ortam)
    {
        if (!Ortamlar.TryGetValue(ortam.ToString(), out var ayar))
        {
            throw new InvalidOperationException($"Entegrasyon:Ortamlar:{ortam} ayarı bulunamadı.");
        }

        return ayar;
    }
}

public class OrtamAyari
{
    /// <summary>NextB1'deki şirketin CompanyId'si (SapItems, PriceLists, SapItemUnitImages).</summary>
    public Guid CompanyId { get; set; }

    /// <summary>NDB linked server üzerinden okunacak HANA şeması (ZRHCONT02 / ZRHCONT02TST).</summary>
    public string HanaSema { get; set; } = string.Empty;

    /// <summary>Fotoğrafların yayınlandığı adres; FotoUrl = FotoBaseUrl + "/" + RelativePath.</summary>
    public string FotoBaseUrl { get; set; } = string.Empty;
}
