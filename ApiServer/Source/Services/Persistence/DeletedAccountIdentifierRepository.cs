using Dapper;
using Npgsql;

namespace ApiServer.Services.Persistence;

public class DeletedAccountIdentifierRepository(NpgsqlDataSource dataSource)
{
    public async Task<bool> Exists(ulong steamId)
    {
        const string sql = """
                           SELECT 1
                           FROM bitcraft_beta.deleted_account_identifiers
                           WHERE steam_id = @SteamId
                           LIMIT 1;
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        var result = await conn.QueryFirstOrDefaultAsync<int?>(sql, new { SteamId = (long)steamId });
        return result.HasValue;
    }

}