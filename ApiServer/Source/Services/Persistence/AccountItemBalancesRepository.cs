using System.Data;
using ApiServer.Config;
using BitCraft.Global;
using Dapper;
using Microsoft.Extensions.Options;
using Npgsql;

namespace ApiServer.Services.Persistence;

public class AccountItemBalancesRepository(NpgsqlDataSource dataSource, IOptions<AppSettings> appSettings)
{
    public const int AwakenedTitleId = 3011;

    public async Task<bool> InsertBalanceAsync(int accountId, int itemId, int balance)
    {
        const string sql = """
                               INSERT INTO bitcraftonline.account_item_balances (account_id, item_id, balance)
                               VALUES (@AccountId, @ItemId, @Balance)
                               ON CONFLICT (account_id, item_id)
                               DO NOTHING
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.ExecuteAsync(sql, new
        {
            AccountId = accountId,
            ItemId = itemId,
            Balance = balance
        }) > 1;
    }

    public async Task<int> IncrementBalanceAsync(int accountId, int itemId, int increment, IDbTransaction? transaction = null)
    {
        const string sql = """
                               INSERT INTO bitcraftonline.account_item_balances (account_id, item_id, balance)
                               VALUES (@AccountId, @ItemId, @Balance)
                               ON CONFLICT (account_id, item_id)
                               DO UPDATE SET balance = account_item_balances.balance + EXCLUDED.balance
                               RETURNING balance;
                           """;

        if (transaction?.Connection != null)
        {
            return await transaction.Connection.ExecuteScalarAsync<int>(sql, new
            {
                AccountId = accountId,
                ItemId = itemId,
                Balance = increment
            }, transaction);
        }

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.ExecuteScalarAsync<int>(sql, new
        {
            AccountId = accountId,
            ItemId = itemId,
            Balance = increment
        });
    }

    public async Task<bool> DecrementBalanceAsync(int accountId, int itemId, int decrement, IDbTransaction? transaction = null)
    {
        const string sql = """
                               UPDATE bitcraftonline.account_item_balances
                               SET balance = GREATEST(0, balance - @Decrement)
                               WHERE account_id = @AccountId
                               AND item_id = @ItemId;
                           """;

        if (transaction?.Connection != null)
        {
            return await transaction.Connection.ExecuteAsync(sql, new
            {
                AccountId = accountId,
                ItemId = itemId,
                Decrement = decrement
            }, transaction) > 0;
        }

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.ExecuteAsync(sql, new
        {
            AccountId = accountId,
            ItemId = itemId,
            Decrement = decrement
        }) > 0;
    }

    public async Task<IEnumerable<(string hubItemType, int itemId, int balance)>> GetBalancesAsync(string identity)
    {
        const string sql = """
                               SELECT aid.type, aid.item_id, aib.balance
                               FROM bitcraftonline.account_item_balances aib
                               JOIN bitcraftonline.account_item_descriptions aid ON aib.item_id = aid.id
                               JOIN bitcraft_beta.account_identifiers ai ON aib.account_id = ai.hub_account_id
                               WHERE ai.identity = @Identity
                               AND aid.type != @TypeFilter;
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.QueryAsync<(string, int, int)>(sql, new
        {
            Identity = identity,
            TypeFilter = "HubOnly"
        });
    }

    public async Task<IEnumerable<(string hubItemType, int itemId, int balance)>> GetSyncableBalancesAsync(string identity)
    {
        const string sql = """
                               SELECT aid.type, aid.item_id, aib.balance
                               FROM bitcraftonline.account_item_balances aib
                               JOIN bitcraftonline.account_item_descriptions aid ON aib.item_id = aid.id
                               JOIN bitcraft_beta.account_identifiers ai ON aib.account_id = ai.hub_account_id
                               WHERE ai.identity = @Identity
                               AND aid.type != @TypeFilter
                               AND (aid.type != @ShardsType OR aid.id = @ShardsItemId);
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.QueryAsync<(string, int, int)>(sql, new
        {
            Identity = identity,
            TypeFilter = "HubOnly",
            ShardsType = nameof(HubItemType.HexiteShards),
            ShardsItemId = appSettings.Value.HexiteShardsItemId
        });
    }
}