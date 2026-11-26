using NextB1Entegrasyon_UK.EntityFrameworkCore;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;

namespace NextB1Entegrasyon_UK.DbMigrator;

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(NextB1Entegrasyon_UKEntityFrameworkCoreModule),
    typeof(NextB1Entegrasyon_UKApplicationContractsModule)
)]
public class NextB1Entegrasyon_UKDbMigratorModule : AbpModule
{
}
