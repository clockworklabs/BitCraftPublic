using System.ComponentModel;
using ApiServer.Config;
using Dapper;
using Microsoft.Extensions.Options;
using Npgsql;

namespace ApiServer.Services.Persistence;

public class SteamMicrotransactionsRepository(NpgsqlDataSource dataSource)
{
    public async Task<ulong> InsertAsync(ulong steamId, int itemId)
    {
        const string sql = """
                           INSERT INTO bitcraft_beta.steam_microtransactions (steam_id, item_id, status)
                           VALUES (@SteamId, @ItemId, @Status)
                           RETURNING order_id;
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.ExecuteScalarAsync<ulong>(sql, new
        {
            SteamId = (long)steamId,
            ItemId = itemId,
            Status = MicrotransactionStatus.Pending.ToString()
        });
    }

    public async Task<MicrotransactionStatus?> GetStatusAsync(ulong orderId)
    {
        const string sql = """
                           SELECT status
                           FROM bitcraft_beta.steam_microtransactions
                           WHERE order_id = @OrderId;
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        var statusString = await conn.QuerySingleOrDefaultAsync<string>(sql, new { OrderId = (long)orderId });

        return Enum.TryParse<MicrotransactionStatus>(statusString, out var status) ? status : null;
    }
    
    public async Task<(ulong steamId, int itemId)> GetSteamIdAndItemIdAsync(ulong orderId)
    {
        const string sql = """
                           SELECT steam_id, item_id
                           FROM bitcraft_beta.steam_microtransactions
                           WHERE order_id = @OrderId;
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.QuerySingleOrDefaultAsync<(ulong, int)>(sql, new { OrderId = (long)orderId });
    }

    public async Task UpdateAsync(ulong orderId, ulong transactionId, MicrotransactionStatus status)
    {
        const string updateSql = """
                                 UPDATE bitcraft_beta.steam_microtransactions
                                 SET transaction_id = @TransactionId,
                                     status = @Status,
                                     updated_at = @UpdatedAt
                                 WHERE order_id = @OrderId;
                                 """;

        await using var conn = await dataSource.OpenConnectionAsync();
        await conn.ExecuteAsync(updateSql, new
        {
            TransactionId = (long)transactionId,
            Status = status.ToString(),
            UpdatedAt = DateTime.UtcNow,
            OrderId = (long)orderId
        });
    }

    public async Task UpdateAsync(ulong orderId, MicrotransactionStatus status)
    {
        const string updateSql = """
                                 UPDATE bitcraft_beta.steam_microtransactions
                                 SET status = @Status,
                                     updated_at = @UpdatedAt
                                 WHERE order_id = @OrderId;
                                 """;

        await using var conn = await dataSource.OpenConnectionAsync();
        await conn.ExecuteAsync(updateSql, new
        {
            Status = status.ToString(),
            UpdatedAt = DateTime.UtcNow,
            OrderId = (long)orderId
        });
    }
}

public enum MicrotransactionStatus
{
    [Description("Before calling InitTxn")]
    Pending,

    [Description("InitTxn returned OK")]
    Initialized,

    [Description("User cancelled the transaction in the Steam overlay")]
    Cancelled,

    [Description("User authorized the transaction in the Steam overlay")]
    Authorized,

    [Description("FinalizeTxn returned OK")]
    Finalized,

    [Description("InitTxn returned an error")]
    InitializeError,

    [Description("FinalizeTxn returned an error")]
    FinalizeError,
}