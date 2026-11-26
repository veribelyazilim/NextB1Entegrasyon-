using Volo.Abp.Account;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.Identity;

namespace NextB1Entegrasyon_ZIRHLI;

[DependsOn(
    typeof(NextB1Entegrasyon_ZIRHLIDomainSharedModule),
    typeof(AbpIdentityApplicationContractsModule),
    typeof(AbpAccountApplicationContractsModule),
    typeof(AbpPermissionManagementApplicationContractsModule)
)]
public class NextB1Entegrasyon_ZIRHLIApplicationContractsModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        NextB1Entegrasyon_ZIRHLIDtoExtensions.Configure();
    }
}
