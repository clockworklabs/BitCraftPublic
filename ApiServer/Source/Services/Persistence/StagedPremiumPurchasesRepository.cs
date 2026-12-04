using System.Data;
using ApiServer.Config;
using Dapper;
using Microsoft.Extensions.Options;
using Npgsql;

namespace ApiServer.Services.Persistence;

public class StagedPremiumPurchasesRepository(NpgsqlDataSource dataSource, IOptions<AppSettings> appSettings, ILogger<StagedPremiumPurchasesRepository> logger)
{
    private readonly string _table = $"bitcraftonline.{appSettings.Value.StagedPremiumPurchasesTable}";

    public async Task InsertAsync(ulong entityId)
    {
        var sql = $"""
                               INSERT INTO {_table} (entity_id)
                               VALUES (@EntityId)
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        await conn.ExecuteAsync(sql, new { EntityId = (decimal)entityId });
    }

    public async Task<IEnumerable<ulong>> GetAll()
    {
        var sql = $"""
                               SELECT entity_id
                               FROM {_table}
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();

        var rows = await conn.QueryAsync<decimal>(sql);
        return rows.Select(d => (ulong)d);
    }

    public async Task DeleteAsync(ulong entityId, IDbTransaction? transaction = null)
    {
        var sql = $"""
                               DELETE FROM {_table}
                               WHERE entity_id = @EntityId;
                           """;

        if (transaction?.Connection != null)
        {
            await transaction.Connection.ExecuteAsync(sql, new { EntityId = (decimal)entityId }, transaction);
            return;
        }
        
        await using var conn = await dataSource.OpenConnectionAsync();
        await conn.ExecuteAsync(sql, new { EntityId = (decimal)entityId });
    }
}