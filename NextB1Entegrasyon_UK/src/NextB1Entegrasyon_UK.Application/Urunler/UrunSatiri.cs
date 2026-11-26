using System;

namespace NextB1Entegrasyon_UK.Urunler;

/// <summary>Vrb_Entegrasyon_Get_UrunListesi proc'unun ikinci sonuç kümesindeki tek satır.</summary>
public class UrunSatiri
{
    public string ItemCode { get; set; } = string.Empty;
    public string? ItemName { get; set; }
    public string? SatisBirimi { get; set; }
    public string? Uretici { get; set; }
    public decimal StokMiktari { get; set; }
    public string? FotoRelativePath { get; set; }
    public int PriceListNo { get; set; }
    public string? PriceListName { get; set; }
    public int? PriceUnit { get; set; }
    public string? PriceUnitName { get; set; }
    public decimal Price { get; set; }
    public decimal PriceWithDiscount { get; set; }
    public decimal NetPrice { get; set; }
    public decimal TotalDiscount { get; set; }
    public decimal VatRate { get; set; }
    public decimal TempPrice { get; set; }
    public decimal TempPriceWithDiscount { get; set; }
    public decimal TempNetPrice { get; set; }
    public DateTime? TempPriceDate1 { get; set; }
    public DateTime? TempPriceDate2 { get; set; }
    public int ScaleUnit { get; set; }
    public string? ScaleUnitName { get; set; }
    public decimal ScaleAmount { get; set; }
    public decimal ScaleDiscountRate { get; set; }
}
