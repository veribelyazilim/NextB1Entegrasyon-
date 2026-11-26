using Volo.Abp.Account;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.Identity;

namespace NextB1Entegrasyon_UK;

[DependsOn(
    typeof(NextB1Entegrasyon_UKDomainSharedModule),
    typeof(AbpIdentityApplicationContractsModule),
    typeof(AbpAccountApplicationContractsModule),
    typeof(AbpPermissionManagementApplicationContractsModule)
)]
public class NextB1Entegrasyon_UKApplicationContractsModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        NextB1Entegrasyon_UKDtoExtensions.Configure();
    }
}
