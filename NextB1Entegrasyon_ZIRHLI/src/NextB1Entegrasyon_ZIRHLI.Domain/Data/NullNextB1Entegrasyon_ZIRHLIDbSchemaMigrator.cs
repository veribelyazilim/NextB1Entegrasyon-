using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace NextB1Entegrasyon_ZIRHLI.Data;

/* This is used if database provider does't define
 * INextB1Entegrasyon_ZIRHLIDbSchemaMigrator implementation.
 */
public class NullNextB1Entegrasyon_ZIRHLIDbSchemaMigrator : INextB1Entegrasyon_ZIRHLIDbSchemaMigrator, ITransientDependency
{
    public Task MigrateAsync()
    {
        return Task.CompletedTask;
    }
}
