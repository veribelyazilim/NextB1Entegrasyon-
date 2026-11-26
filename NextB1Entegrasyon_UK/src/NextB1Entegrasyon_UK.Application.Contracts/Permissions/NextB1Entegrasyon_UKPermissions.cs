namespace NextB1Entegrasyon_UK.Permissions;

public static class NextB1Entegrasyon_UKPermissions
{
    public const string GroupName = "NextB1Entegrasyon_UK";

    /// <summary>Dış firmaların ürün listesi ve ürün fotoğrafı uçlarına erişimi.</summary>
    public const string Urun = GroupName + ".Urun";

    /// <summary>Firma (OpenIddict client) ekleme, secret yenileme, yetki verme. Sadece bizim admin.</summary>
    public const string FirmaYonetimi = GroupName + ".FirmaYonetimi";
}
