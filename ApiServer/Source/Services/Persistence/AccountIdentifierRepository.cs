using System.Data;
using ApiServer.Config;
using Dapper;
using Microsoft.Extensions.Options;
using Npgsql;

namespace ApiServer.Services.Persistence;

public class AccountIdentifierRepository(IOptions<AppSettings> appSettings, NpgsqlDataSource dataSource)
{
    public async Task InsertAsync(int hubAccountId, string identity, string authToken, ulong? steamId)
    {
        const string sql = """
                           INSERT INTO bitcraft_beta.account_identifiers (hub_account_id, identity, auth_token, steam_id)
                           VALUES (@HubAccountId, @Identity, pgp_sym_encrypt(@AuthToken, @EncryptionKey), @SteamId);
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        await conn.ExecuteAsync(sql, new
        {
            HubAccountId = hubAccountId,
            Identity = identity,
            AuthToken = authToken,
            SteamId = (long?)steamId,
            EncryptionKey = appSettings.Value.PostgresEncryptionKey
        });
    }

    public async Task<string?> GetIdentityAsync(int hubAccountId)
    {
        const string sql = """
                               SELECT identity
                               FROM bitcraft_beta.account_identifiers
                               WHERE hub_account_id = @HubAccountId;
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.QuerySingleOrDefaultAsync<string?>(sql, new { HubAccountId = hubAccountId });
    }

    public async Task<string?> GetAuthTokenAsync(int hubAccountId)
    {
        const string sql = """
                               SELECT pgp_sym_decrypt(auth_token, @EncryptionKey) AS auth_token
                               FROM bitcraft_beta.account_identifiers
                               WHERE hub_account_id = @HubAccountId;
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.QuerySingleOrDefaultAsync<string?>(sql, new
        {
            HubAccountId = hubAccountId,
            EncryptionKey = appSettings.Value.PostgresEncryptionKey
        });
    }

    public async Task<string?> GetEmailByAuthTokenAsync(string authToken)
    {
        const string sql = """
                           SELECT wu.email
                           FROM bitcraft_beta.account_identifiers ai
                           JOIN bitcraftonline.hub_account ha ON ha.id = ai.hub_account_id
                           JOIN bitcraftonline.website_user wu ON wu.id = ha.user_id
                           WHERE pgp_sym_decrypt(ai.auth_token, @EncryptionKey) = @AuthToken
                           LIMIT 1;
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.QuerySingleOrDefaultAsync<string?>(sql, new
        {
            AuthToken = authToken,
            EncryptionKey = appSettings.Value.PostgresEncryptionKey
        });
    }

    public async Task<ulong?> GetSteamIdAsync(string identity)
    {
        const string sql = """
                           SELECT steam_id
                           FROM bitcraft_beta.account_identifiers
                           WHERE identity = @Identity
                           LIMIT 1;
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.QuerySingleOrDefaultAsync<ulong?>(sql, new
        {
            Identity = identity,
        });
    }

    public async Task<int?> GetHubAccountId(ulong steamId)
    {
        const string sql = """
                           SELECT hub_account_id
                           FROM bitcraft_beta.account_identifiers
                           WHERE steam_id = @SteamId;
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.QuerySingleOrDefaultAsync<int?>(sql, new { SteamId = (long)steamId });
    }

    public async Task<int?> GetHubAccountId(string identity, IDbTransaction? transaction = null)
    {
        const string sql = """
                           SELECT hub_account_id
                           FROM bitcraft_beta.account_identifiers
                           WHERE identity = @Identity;
                           """;

        if (transaction?.Connection != null)
        {
            return await transaction.Connection.QuerySingleOrDefaultAsync<int?>(sql, new { Identity = identity }, transaction);
        }

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.QuerySingleOrDefaultAsync<int?>(sql, new { Identity = identity });
    }

    public async Task<(int? hubAccountId, string? identity, string? authToken)> GetHubAccountIdAndIdentityAndAuthToken(ulong steamId)
    {
        const string sql = """
                           SELECT hub_account_id, identity, pgp_sym_decrypt(auth_token, @EncryptionKey) AS auth_token
                           FROM bitcraft_beta.account_identifiers
                           WHERE steam_id = @SteamId;
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.QuerySingleOrDefaultAsync<(int?, string?, string?)>(sql, new
        {
            EncryptionKey = appSettings.Value.PostgresEncryptionKey,
            SteamId = (long)steamId
        });
    }

    public async Task<(ulong steamId, bool hasUpdated)> GetOrUpdateSteamIdAsync(int hubAccountId, ulong steamId)
    {
        const string getSql = """
                              SELECT steam_id
                              FROM bitcraft_beta.account_identifiers
                              WHERE hub_account_id = @HubAccountId;
                              """;

        const string updateSql = """
                                 UPDATE bitcraft_beta.account_identifiers
                                 SET steam_id = @SteamId
                                 WHERE hub_account_id = @HubAccountId;
                                 """;

        await using var conn = await dataSource.OpenConnectionAsync();
        await using var transaction = await conn.BeginTransactionAsync();

        try
        {
            var existingSteamId = await conn.QuerySingleOrDefaultAsync<ulong?>(getSql, new { HubAccountId = hubAccountId }, transaction: transaction);
            if (existingSteamId.HasValue)
            {
                await transaction.CommitAsync();
                return (existingSteamId.Value, false);
            }

            await conn.ExecuteAsync(updateSql, new
            {
                HubAccountId = hubAccountId,
                SteamId = (long)steamId
            }, transaction: transaction);

            await transaction.CommitAsync();
            return (steamId, true);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}
