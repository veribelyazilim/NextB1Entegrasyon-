using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Account;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.VirtualFileSystem;
using Volo.Abp.Identity;

namespace NextB1Entegrasyon_ZIRHLI;

[DependsOn(
    typeof(NextB1Entegrasyon_ZIRHLIApplicationContractsModule),
    typeof(AbpPermissionManagementHttpApiClientModule),
    typeof(AbpAccountHttpApiClientModule),
    typeof(AbpIdentityHttpApiClientModule)
)]
public class NextB1Entegrasyon_ZIRHLIHttpApiClientModule : AbpModule
{
    public const string RemoteServiceName = "Default";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClientProxies(
            typeof(NextB1Entegrasyon_ZIRHLIApplicationContractsModule).Assembly,
            RemoteServiceName
        );

        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<NextB1Entegrasyon_ZIRHLIHttpApiClientModule>();
        });
    }
}
