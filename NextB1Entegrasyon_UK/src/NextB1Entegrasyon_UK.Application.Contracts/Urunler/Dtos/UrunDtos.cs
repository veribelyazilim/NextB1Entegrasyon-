using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using NextB1Entegrasyon_UK.Entegrasyon;

namespace NextB1Entegrasyon_UK.Urunler.Dtos;

public class UrunListeInput
{
    /// <summary>Zorunlu: Canli veya Test. CompanyId ve HANA şeması buna göre seçilir.</summary>
    [Required]
    [EnumDataType(typeof(EntegrasyonOrtami))]
    public EntegrasyonOrtami? Ortam { get; set; }

    [Range(1, int.MaxValue)]
    public int Sayfa { get; set; } = 1;

    [Range(1, 5000)]
    public int SayfaBoyutu { get; set; } = 100;

    /// <summary>Dolu gelirse sadece bu ürün döner.</summary>
    [StringLength(50)]
    public string? ItemCode { get; set; }
}

public class UrunDto
{
    public string ItemCode { get; set; } = string.Empty;
    public string? Ad { get; set; }
    public string? SatisBirimi { get; set; }
    public string? Uretici { get; set; }
    public decimal StokMiktari { get; set; }

    /// <summary>Kasada kullanılan fotoğrafın linki (ukimages); fotoğraf yoksa null.</summary>
    public string? FotoUrl { get; set; }

    public List<UrunFiyatDto> Fiyatlar { get; set; } = new();
}

public class UrunFiyatDto
{
    public int FiyatListesiNo { get; set; }
    public string? FiyatListesiAdi { get; set; }
    public int? BirimNo { get; set; }
    public string? Birim { get; set; }
    public decimal Fiyat { get; set; }

    /// <summary>KDV dahil fiyat (PriceLists.NetPrice).</summary>
    public decimal NetFiyat { get; set; }
    public decimal KdvOrani { get; set; }

    public decimal KampanyaFiyati { get; set; }
    public decimal KampanyaIndirimliFiyat { get; set; }
    public decimal KampanyaNetFiyat { get; set; }
    public DateTime? KampanyaBaslangic { get; set; }
    public DateTime? KampanyaBitis { get; set; }

    // Barem: miktara bağlı indirim (örn. 10 BOX ve üstü alana %10). Barem yoksa hepsi null.
    public decimal? BaremMiktari { get; set; }
    public string? BaremBirimi { get; set; }
    public decimal? BaremIndirimOrani { get; set; }

    /// <summary>Barem uygulanınca birim başına düşen indirim (PriceLists.TotalDiscount).</summary>
    public decimal? BaremIndirimTutari { get; set; }

    /// <summary>Barem uygulanmış birim fiyat (PriceLists.PriceWithDiscount).</summary>
    public decimal? BaremIndirimliFiyat { get; set; }
}
