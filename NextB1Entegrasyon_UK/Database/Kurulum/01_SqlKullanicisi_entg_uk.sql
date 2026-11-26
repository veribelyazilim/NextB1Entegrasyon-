/* =====================================================================
   API icin ayri SQL kullanicisi: entg_uk
   ---------------------------------------------------------------------
   API (HttpApi.Host) veritabanina sa yerine bu kullaniciyla baglanir.
   Verilen yetkiler sadece API'nin ihtiyaci kadardir:
     NextB1Entegrasyon_UK : okuma + yazma (token, yetki, audit log)
                            + Vrb_Entegrasyon_Get_UrunListesi calistirma
     NextB1               : sadece PriceLists, SapItems, SapItemUnitImages okuma
     NDB (HANA)           : ek ayar gerekmez; linked server her login'i
                            "System" HANA kullanicisina esliyor.

   Proc dinamik SQL (Exec) kullandigi icin NextB1 tablolarina dogrudan
   SELECT yetkisi gerekir.

   DbMigrator bu kullaniciyi KULLANMAZ; migration'lar yerel
   appsettings.secrets.json'daki yetkili kullaniciyla calismaya devam eder.

   Calistirmadan once <SIFRE> yerine guclu bir sifre yazin.
   ===================================================================== */

Use master;
If Not Exists (Select 1 From sys.server_principals Where name = 'entg_uk')
    Create Login entg_uk With Password = '<SIFRE>', Default_Database = NextB1Entegrasyon_UK, Check_Policy = On, Check_Expiration = Off;
Go

Use NextB1Entegrasyon_UK;
If Not Exists (Select 1 From sys.database_principals Where name = 'entg_uk')
    Create User entg_uk For Login entg_uk;
Alter Role db_datareader Add Member entg_uk;
Alter Role db_datawriter Add Member entg_uk;
Grant Execute On dbo.Vrb_Entegrasyon_Get_UrunListesi To entg_uk;
Go

Use NextB1;
If Not Exists (Select 1 From sys.database_principals Where name = 'entg_uk')
    Create User entg_uk For Login entg_uk;
Grant Select On dbo.PriceLists        To entg_uk;
Grant Select On dbo.SapItems          To entg_uk;
Grant Select On dbo.SapItemUnitImages To entg_uk;
Go

/* Kontrol: entg_uk ile baglanip asagidakini calistirin, sonuc donmeli.
   Use NextB1Entegrasyon_UK;
   Exec dbo.Vrb_Entegrasyon_Get_UrunListesi
        @CompanyId = '118D5747-5098-243F-7BFA-3A246ACBA01F',
        @HanaSema = 'ZRHCONT02', @Sayfa = 1, @SayfaBoyutu = 5;
*/
