using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Volo.Abp.DependencyInjection;

namespace NextB1Entegrasyon_ZIRHLI.Entegrasyon;

/// <summary>
/// Kendi DB'mizdeki (Default connection string) Vrb_Entegrasyon_* proc'larını Dapper ile çağırır.
/// </summary>
public class ProcCalistirici : ITransientDependency
{
    private const int KomutZamanAsimiSaniye = 120;

    private readonly string _connStr;

    public ProcCalistirici(IConfiguration configuration)
    {
        _connStr = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default bulunamadı.");
    }

    /// <summary>
    /// Proc'u çalıştırır; birden fazla sonuç kümesini okumak için <paramref name="oku"/> kullanılır.
    /// </summary>
    public async Task<T> CokluSonucAsync<T>(
        string procAdi,
        object parametreler,
        Func<SqlMapper.GridReader, Task<T>> oku,
        CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(_connStr);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            commandText: procAdi,
            parameters: parametreler,
            commandType: CommandType.StoredProcedure,
            commandTimeout: KomutZamanAsimiSaniye,
            cancellationToken: cancellationToken
        );

        await using var grid = await connection.QueryMultipleAsync(command);

        return await oku(grid);
    }
}
