using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace NextB1Entegrasyon_UK.Data;

/* This is used if database provider does't define
 * INextB1Entegrasyon_UKDbSchemaMigrator implementation.
 */
public class NullNextB1Entegrasyon_UKDbSchemaMigrator : INextB1Entegrasyon_UKDbSchemaMigrator, ITransientDependency
{
    public Task MigrateAsync()
    {
        return Task.CompletedTask;
    }
}
