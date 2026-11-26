using Volo.Abp.PermissionManagement;
using Volo.Abp.Account;
using Volo.Abp.Identity;
using Volo.Abp.AutoMapper;
using Volo.Abp.Modularity;

namespace NextB1Entegrasyon_UK;

[DependsOn(
    typeof(NextB1Entegrasyon_UKDomainModule),
    typeof(NextB1Entegrasyon_UKApplicationContractsModule),
    typeof(AbpPermissionManagementApplicationModule),
    typeof(AbpIdentityApplicationModule),
    typeof(AbpAccountApplicationModule)
    )]
public class NextB1Entegrasyon_UKApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpAutoMapperOptions>(options =>
        {
            options.AddMaps<NextB1Entegrasyon_UKApplicationModule>();
        });
    }
}
