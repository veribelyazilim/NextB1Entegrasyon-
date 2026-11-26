using NextB1Entegrasyon_ZIRHLI.EntityFrameworkCore;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;

namespace NextB1Entegrasyon_ZIRHLI.DbMigrator;

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(NextB1Entegrasyon_ZIRHLIEntityFrameworkCoreModule),
    typeof(NextB1Entegrasyon_ZIRHLIApplicationContractsModule)
)]
public class NextB1Entegrasyon_ZIRHLIDbMigratorModule : AbpModule
{
}
