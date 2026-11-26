namespace NextB1Entegrasyon_ZIRHLI.Permissions;

public static class NextB1Entegrasyon_ZIRHLIPermissions
{
    public const string GroupName = "NextB1Entegrasyon_ZIRHLI";

    /// <summary>Firma (OpenIddict client) ekleme, secret yenileme, yetki verme. Sadece bizim admin.</summary>
    public const string FirmaYonetimi = GroupName + ".FirmaYonetimi";
}
