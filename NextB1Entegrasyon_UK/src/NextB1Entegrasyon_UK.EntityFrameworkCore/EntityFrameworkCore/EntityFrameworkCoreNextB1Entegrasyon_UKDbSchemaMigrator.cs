using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NextB1Entegrasyon_UK.Data;
using Volo.Abp.DependencyInjection;

namespace NextB1Entegrasyon_UK.EntityFrameworkCore;

public class EntityFrameworkCoreNextB1Entegrasyon_UKDbSchemaMigrator
    : INextB1Entegrasyon_UKDbSchemaMigrator, ITransientDependency
{
    private readonly IServiceProvider _serviceProvider;

    public EntityFrameworkCoreNextB1Entegrasyon_UKDbSchemaMigrator(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task MigrateAsync()
    {
        /* We intentionally resolving the NextB1Entegrasyon_UKDbContext
         * from IServiceProvider (instead of directly injecting it)
         * to properly get the connection string of the current tenant in the
         * current scope.
         */

        await _serviceProvider
            .GetRequiredService<NextB1Entegrasyon_UKDbContext>()
            .Database
            .MigrateAsync();
    }
}
