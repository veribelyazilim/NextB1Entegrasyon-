using NextB1Entegrasyon_UK.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace NextB1Entegrasyon_UK.Permissions;

public class NextB1Entegrasyon_UKPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var grup = context.AddGroup(NextB1Entegrasyon_UKPermissions.GroupName);

        grup.AddPermission(NextB1Entegrasyon_UKPermissions.Urun, L("Permission:Urun"));
        grup.AddPermission(NextB1Entegrasyon_UKPermissions.FirmaYonetimi, L("Permission:FirmaYonetimi"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<NextB1Entegrasyon_UKResource>(name);
    }
}
