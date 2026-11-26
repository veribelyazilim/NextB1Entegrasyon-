using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using NextB1Entegrasyon_UK.Entegrasyon;
using NextB1Entegrasyon_UK.Permissions;
using NextB1Entegrasyon_UK.Urunler.Dtos;
using Volo.Abp.Application.Dtos;

namespace NextB1Entegrasyon_UK.Urunler;

/// <summary>
/// Dış firmalara ürün verisi. GET /api/app/urun?ortam=Canli|Test&amp;sayfa=1&amp;sayfaBoyutu=100
/// </summary>
[Authorize(NextB1Entegrasyon_UKPermissions.Urun)]
public class UrunAppService : NextB1Entegrasyon_UKAppService, IUrunAppService
{
    private const string UrunListesiProc = "dbo.Vrb_Entegrasyon_Get_UrunListesi";

    private readonly ProcCalistirici _procCalistirici;
    private readonly EntegrasyonAyarlari _ayarlar;

    public UrunAppService(
        ProcCalistirici procCalistirici,
        IOptions<EntegrasyonAyarlari> ayarlar)
    {
        _procCalistirici = procCalistirici;
        _ayarlar = ayarlar.Value;
    }

    public async Task<PagedResultDto<UrunDto>> GetListAsync(UrunListeInput input)
    {
        var ortam = _ayarlar.Getir(input.Ortam!.Value);

        var (toplam, satirlar) = await _procCalistirici.CokluSonucAsync(
            UrunListesiProc,
            new
            {
                CompanyId = ortam.CompanyId,
                HanaSema = ortam.HanaSema,
                Sayfa = input.Sayfa,
                SayfaBoyutu = input.SayfaBoyutu,
                ItemCode = string.IsNullOrWhiteSpace(input.ItemCode) ? null : input.ItemCode.Trim()
            },
            async grid =>
            {
                var toplam = await grid.ReadSingleAsync<int>();
                var satirlar = (await grid.ReadAsync<UrunSatiri>()).ToList();
                return (toplam, satirlar);
            });

        var fotoBaseUrl = ortam.FotoBaseUrl.TrimEnd('/');

        var urunler = satirlar
            .GroupBy(s => s.ItemCode)
            .Select(g => UrunOlustur(g, fotoBaseUrl))
            .ToList();

        return new PagedResultDto<UrunDto>(toplam, urunler);
    }

    private static UrunDto UrunOlustur(IGrouping<string, UrunSatiri> urunSatirlari, string fotoBaseUrl)
    {
        var ilk = urunSatirlari.First();

        return new UrunDto
        {
            ItemCode = ilk.ItemCode,
            Ad = ilk.ItemName,
            SatisBirimi = ilk.SatisBirimi,
            Uretici = ilk.Uretici,
            StokMiktari = ilk.StokMiktari,
            // NextB1'deki kurgu: SapItemImageStorage:BaseUrl + "/" + RelativePath
            FotoUrl = string.IsNullOrWhiteSpace(ilk.FotoRelativePath)
                ? null
                : $"{fotoBaseUrl}/{ilk.FotoRelativePath.Replace('\\', '/').TrimStart('/')}",
            Fiyatlar = urunSatirlari
                .Select(FiyatOlustur)
                .ToList()
        };
    }

    /// <summary>
    /// PriceLists'te ürün + fiyat listesi + birim başına tek satır vardır.
    /// Barem aynı satırdadır: ScaleAmount > 0 ise Barem* alanları dolar, değilse null kalır.
    /// </summary>
    private static UrunFiyatDto FiyatOlustur(UrunSatiri s)
    {
        var baremVar = s.ScaleAmount > 0;

        return new UrunFiyatDto
        {
            FiyatListesiNo = s.PriceListNo,
            FiyatListesiAdi = s.PriceListName,
            BirimNo = s.PriceUnit,
            Birim = s.PriceUnitName,
            Fiyat = s.Price,
            NetFiyat = s.NetPrice,
            KdvOrani = s.VatRate,
            KampanyaFiyati = s.TempPrice,
            KampanyaIndirimliFiyat = s.TempPriceWithDiscount,
            KampanyaNetFiyat = s.TempNetPrice,
            KampanyaBaslangic = s.TempPriceDate1,
            KampanyaBitis = s.TempPriceDate2,
            BaremMiktari = baremVar ? s.ScaleAmount : null,
            BaremBirimi = baremVar ? s.ScaleUnitName : null,
            BaremIndirimOrani = baremVar ? s.ScaleDiscountRate : null,
            BaremIndirimTutari = baremVar ? s.TotalDiscount : null,
            BaremIndirimliFiyat = baremVar ? s.PriceWithDiscount : null
        };
    }
}
