# NextB1Entegrasyon deploy

Repo kökünde `Deploy\Deploy.cmd` çalıştırın (NextB1'deki `Deploy` ile aynı mantık).

## Akış

1. Proje ve ortam seçilir (`targets.json`). Şu an tek hedef: **UK / Prod** → `\\172.22.16.163\c$\inetpub\wwwroot\apiNextB1Entegrasyon_UK`.
2. Canlı için `Emin misiniz? (Y/N)` onayı, ardından `Migration uygulansın mı? (E/H)`.
3. `dotnet publish -c Release` → `artifacts\deploy\<proje>\<tarih>-<ortam>\package`.
4. `web.config` içinde `ASPNETCORE_ENVIRONMENT` / `DOTNET_ENVIRONMENT` ortama göre yazılır.
5. Sunucudaki mevcut dosyalar `...\backup` klasörüne yedeklenir.
6. `app_offline.htm` ile uygulama bakıma alınır.
7. Migration seçildiyse `DbMigrator` yerel makineden çalışır (hedef ortamın `appsettings.<Ortam>.json` ayarları + DbMigrator klasöründeki yerel `appsettings.secrets.json`). DbMigrator sunucuya kopyalanmaz.
8. Robocopy ile kopyalanır. Hata olursa yedekten otomatik geri dönülür.
9. Bakımdan çıkılır, `DEPLOY TAMAMLANDI` yazılır.
10. Yerelde `artifacts\deploy\<proje>\` altında sadece en yeni `YedekSayisi` (targets.json, varsayılan 3) deploy klasörü bırakılır, eskileri silinir. Başarısız deploy'da hiçbir şey silinmez.

Hedef önceki bir deploy'dan bakımda kaldıysa kurtarma menüsü çıkar (yedekten dön / sadece bakımdan çıkar / devam et).

## Şifreler

- Gerçek connection string `appsettings.secrets.json` içindedir; git'e girmez, pakete girmez.
- Deploy, sunucudaki `appsettings.secrets.json` dosyasına dokunmaz.
- Sunucuda bu dosya yoksa (ilk deploy) betik sorar: yereldeki dosya sunucuya kopyalansın mı?

## Kontrol

```powershell
.\Deploy\deploy.ps1 -DryRun
```

DryRun hedef klasöre erişimi ve secrets dosyalarının varlığını kontrol eder; publish, migration veya kopyalama yapmaz.

## Bu betiğin yapmadıkları

IIS sitesi, uygulama havuzu, DNS, SSL sertifikası ve .NET Hosting Bundle kurulumu elle yapılır.
Migration hata verirse veritabanı değişiklikleri otomatik geri alınmaz; dosya yedeği DB'yi geri döndürmez.

## Yeni hedef (ör. ZIRHLI)

`targets.json` içine aynı yapıda yeni bir proje ekleyin (`Project`, `Dll`, `Secrets`, `Environments`). Menü otomatik gösterir.
