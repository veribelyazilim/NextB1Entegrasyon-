/* =====================================================================
   Vrb_Entegrasyon_Get_UrunListesi
   ---------------------------------------------------------------------
   NextB1Entegrasyon_UK DB'sinde durur. Dis firmalara (uk_website vb.)
   urun listesini verir: ad, satis birimi, marka, stok, kasada kullanilan
   fotograf, tum fiyat listelerindeki fiyatlar ve kademe indirimleri.

   Kaynaklar:
     NextB1.dbo.PriceLists        -> fiyat, kampanya, kademe
     NextB1.dbo.SapItems          -> ad, satis birimi, marka
     NextB1.dbo.SapItemUnitImages -> KasadaKullanilsin = 1 olan fotograf
     NDB (HANA) @HanaSema.OITW    -> tum depolarin OnHand toplami
     NDB (HANA) @HanaSema.OUOM    -> PriceUnit / ScaleUnit birim kodlari

   PriceLists'te urun + fiyat listesi + birim basina tek satir vardir;
   kademe (ScaleUnit/ScaleAmount/ScaleDiscountRate) ayni satirdadir.
   PriceWithDiscount kademe indirimi uygulanmis fiyattir.

   Canli / Test ayrimi API'den gelir: @CompanyId ve @HanaSema
   (ZRHCONT02 / ZRHCONT02TST) appsettings'teki ortama gore gonderilir.
   @HanaSema sadece bu iki degerden biri olabilir.

   Sayfalama urun (ItemCode) bazindadir. Iki sonuc kumesi doner:
     1) ToplamUrun
     2) Satirlar (urun x fiyat listesi x birim)
   Gruplama API tarafinda yapilir.

   @ItemCode dolu gelirse sadece o urun doner.
   Fotograf linki API'de FotoBaseUrl + '/' + FotoRelativePath olarak kurulur.
   ===================================================================== */

Create Or Alter Procedure dbo.Vrb_Entegrasyon_Get_UrunListesi
(
    @CompanyId   UniqueIdentifier,
    @HanaSema    VarChar(50),
    @Sayfa       Int = 1,
    @SayfaBoyutu Int = 100,
    @ItemCode    NVarChar(50) = Null
)
As
Begin
    Set NoCount On;

    If IsNull(@HanaSema, '') Not In ('ZRHCONT02', 'ZRHCONT02TST')
    Begin
        RaisError('Gecersiz @HanaSema: %s', 16, 1, @HanaSema);
        Return;
    End

    If IsNull(@Sayfa, 0) < 1 Set @Sayfa = 1;
    If IsNull(@SayfaBoyutu, 0) < 1 Set @SayfaBoyutu = 100;
    If @SayfaBoyutu > 5000 Set @SayfaBoyutu = 5000;

    Declare @St VarChar(Max);

    Set @St = '
    Select p.ItemCode
      Into #Urun
      From NextB1.dbo.PriceLists p
     Where p.CompanyId = ''@CompanyId''
       And p.IsDeleted = 0
       ' + Case When IsNull(@ItemCode, '') <> '' Then ' And p.ItemCode = ''' + Replace(@ItemCode, '''', '''''') + ''' ' Else '' End + '
     Group By p.ItemCode;

    Select Count(*) As ToplamUrun From #Urun;

    Select u.ItemCode
      Into #Sayfa
      From #Urun u
     Order By u.ItemCode
     OffSet ' + Cast((@Sayfa - 1) * @SayfaBoyutu As VarChar(20)) + ' Rows Fetch Next ' + Cast(@SayfaBoyutu As VarChar(20)) + ' Rows Only;

    Select s.ItemCode, s.OnHand
      Into #Stok
      From OpenQuery(NDB, ''Select "ItemCode", Sum("OnHand") As "OnHand" From @HanaSema."OITW" Group By "ItemCode"'') s;

    Select b.UomEntry, b.UomCode
      Into #Birim
      From OpenQuery(NDB, ''Select "UomEntry", "UomCode" From @HanaSema."OUOM"'') b;

    Select p.ItemCode,
           i.ItemName,
           i.SalesUnit                             As SatisBirimi,
           i.FirmName                              As Uretici,
           IsNull(st.OnHand, 0)                    As StokMiktari,
           f.RelativePath                          As FotoRelativePath,
           p.PriceListNo,
           p.PriceListName,
           p.PriceUnit,
           pb.UomCode                              As PriceUnitName,
           p.Price,
           p.PriceWithDiscount,
           p.NetPrice,
           p.TotalDiscount,
           p.VatRate,
           p.TempPrice,
           p.TempPriceWithDiscount,
           p.TempNetPrice,
           p.TempPriceDate1,
           p.TempPriceDate2,
           p.ScaleUnit,
           sb.UomCode                              As ScaleUnitName,
           p.ScaleAmount,
           p.ScaleDiscountRate
      From #Sayfa sy
     Inner Join NextB1.dbo.PriceLists p On p.ItemCode = sy.ItemCode
                                       And p.CompanyId = ''@CompanyId''
                                       And p.IsDeleted = 0
     Outer Apply (Select Top 1 si.ItemName, si.SalesUnit, si.FirmName
                    From NextB1.dbo.SapItems si
                   Where si.ItemCode = p.ItemCode
                     And si.CompanyId = ''@CompanyId''
                     And si.IsDeleted = 0) i
      Left Join #Stok st On st.ItemCode = p.ItemCode
      Left Join #Birim pb On pb.UomEntry = p.PriceUnit
      Left Join #Birim sb On sb.UomEntry = p.ScaleUnit
     Outer Apply (Select Top 1 im.RelativePath
                    From NextB1.dbo.SapItemUnitImages im
                   Where im.CompanyId = ''@CompanyId''
                     And im.ItemCode = p.ItemCode
                     And im.KasadaKullanilsin = 1
                     And im.IsDeleted = 0
                   Order By im.CreationTime Desc) f
     Order By p.ItemCode, p.PriceListNo, p.PriceUnit, p.ScaleAmount;
    ';

    Set @St = Replace(@St, '@CompanyId', Cast(@CompanyId As VarChar(36)));
    Set @St = Replace(@St, '@HanaSema', @HanaSema);

    Print @St;
    Exec(@St);
End
GO
