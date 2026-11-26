using NextB1Entegrasyon_ZIRHLI.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace NextB1Entegrasyon_ZIRHLI.Permissions;

public class NextB1Entegrasyon_ZIRHLIPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var grup = context.AddGroup(NextB1Entegrasyon_ZIRHLIPermissions.GroupName);

        grup.AddPermission(NextB1Entegrasyon_ZIRHLIPermissions.FirmaYonetimi, L("Permission:FirmaYonetimi"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<NextB1Entegrasyon_ZIRHLIResource>(name);
    }
}
