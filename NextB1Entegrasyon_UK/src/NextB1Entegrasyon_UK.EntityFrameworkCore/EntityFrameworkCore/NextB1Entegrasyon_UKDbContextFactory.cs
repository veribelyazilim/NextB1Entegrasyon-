using System;
using System.IO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace NextB1Entegrasyon_UK.EntityFrameworkCore;

/* This class is needed for EF Core console commands
 * (like Add-Migration and Update-Database commands) */
public class NextB1Entegrasyon_UKDbContextFactory : IDesignTimeDbContextFactory<NextB1Entegrasyon_UKDbContext>
{
    public NextB1Entegrasyon_UKDbContext CreateDbContext(string[] args)
    {
        var configuration = BuildConfiguration();
        
        NextB1Entegrasyon_UKEfCoreEntityExtensionMappings.Configure();

        var builder = new DbContextOptionsBuilder<NextB1Entegrasyon_UKDbContext>()
            .UseSqlServer(configuration.GetConnectionString("Default"));
        
        return new NextB1Entegrasyon_UKDbContext(builder.Options);
    }

    private static IConfigurationRoot BuildConfiguration()
    {
        var builder = new ConfigurationBuilder()
            .SetBasePath(Path.Combine(Directory.GetCurrentDirectory(), "../NextB1Entegrasyon_UK.DbMigrator/"))
            .AddJsonFile("appsettings.json", optional: false);

        return builder.Build();
    }
}
