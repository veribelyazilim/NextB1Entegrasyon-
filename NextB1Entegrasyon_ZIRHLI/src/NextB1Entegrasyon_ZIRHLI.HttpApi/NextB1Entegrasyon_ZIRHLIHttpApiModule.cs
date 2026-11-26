using Localization.Resources.AbpUi;
using NextB1Entegrasyon_ZIRHLI.Localization;
using Volo.Abp.Account;
using Volo.Abp.Identity;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement.HttpApi;
using Volo.Abp.Localization;

namespace NextB1Entegrasyon_ZIRHLI;

 [DependsOn(
    typeof(NextB1Entegrasyon_ZIRHLIApplicationContractsModule),
    typeof(AbpPermissionManagementHttpApiModule),
    typeof(AbpAccountHttpApiModule),
    typeof(AbpIdentityHttpApiModule)
    )]
public class NextB1Entegrasyon_ZIRHLIHttpApiModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        ConfigureLocalization();
    }

    private void ConfigureLocalization()
    {
        Configure<AbpLocalizationOptions>(options =>
        {
            options.Resources
                .Get<NextB1Entegrasyon_ZIRHLIResource>()
                .AddBaseTypes(
                    typeof(AbpUiResource)
                );
        });
    }
}
