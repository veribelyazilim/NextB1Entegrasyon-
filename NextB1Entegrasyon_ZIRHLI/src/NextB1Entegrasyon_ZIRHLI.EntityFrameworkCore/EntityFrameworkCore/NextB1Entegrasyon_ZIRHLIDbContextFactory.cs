using System;
using System.IO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace NextB1Entegrasyon_ZIRHLI.EntityFrameworkCore;

/* This class is needed for EF Core console commands
 * (like Add-Migration and Update-Database commands) */
public class NextB1Entegrasyon_ZIRHLIDbContextFactory : IDesignTimeDbContextFactory<NextB1Entegrasyon_ZIRHLIDbContext>
{
    public NextB1Entegrasyon_ZIRHLIDbContext CreateDbContext(string[] args)
    {
        var configuration = BuildConfiguration();
        
        NextB1Entegrasyon_ZIRHLIEfCoreEntityExtensionMappings.Configure();

        var builder = new DbContextOptionsBuilder<NextB1Entegrasyon_ZIRHLIDbContext>()
            .UseSqlServer(configuration.GetConnectionString("Default"));
        
        return new NextB1Entegrasyon_ZIRHLIDbContext(builder.Options);
    }

    private static IConfigurationRoot BuildConfiguration()
    {
        var builder = new ConfigurationBuilder()
            .SetBasePath(Path.Combine(Directory.GetCurrentDirectory(), "../NextB1Entegrasyon_ZIRHLI.DbMigrator/"))
            .AddJsonFile("appsettings.json", optional: false);

        return builder.Build();
    }
}
