using System.Data;
using Dapper;
using Npgsql;

namespace ApiServer.Services.Persistence;

public class AccountItemDescriptionsRepository(NpgsqlDataSource dataSource)
{
    public async Task<int?> GetMaxId(IDbTransaction? transaction = null)
    {
        const string sql = """
                               SELECT MAX(id)
                               FROM bitcraftonline.account_item_descriptions
                           """;

        if (transaction?.Connection != null)
        {
            return await transaction.Connection.QuerySingleOrDefaultAsync<int?>(sql, transaction: transaction);
        }

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.QuerySingleOrDefaultAsync<int?>(sql);
    }

    public async Task<int?> GetItemId(int itemDescriptionId, IDbTransaction? transaction = null)
    {
        const string sql = """
                               SELECT id
                               FROM bitcraftonline.account_item_descriptions
                               WHERE item_id = @ItemDescriptionId
                           """;

        if (transaction?.Connection != null)
        {
            return await transaction.Connection.QuerySingleOrDefaultAsync<int?>(sql, new
            {
                ItemDescriptionId = itemDescriptionId,
            }, transaction);
        }

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.QuerySingleOrDefaultAsync<int?>(sql, new
        {
            ItemDescriptionId = itemDescriptionId,
        });
    }

    public async Task<bool> InsertIfMissingAsync(int id, int itemDescriptionId, string name, string description, string type, IDbTransaction? transaction = null)
    {
        const string sql = """
                               INSERT INTO bitcraftonline.account_item_descriptions (id, item_id, name, description, type)
                               SELECT @Id, @ItemDescriptionId, @Name, @Description, @Type
                               WHERE NOT EXISTS (
                                   SELECT 1
                                   FROM bitcraftonline.account_item_descriptions
                                   WHERE item_id = @ItemDescriptionId
                               )
                           """;

        if (transaction?.Connection != null)
        {
            return await transaction.Connection.ExecuteAsync(sql, new
            {
                Id = id,
                ItemDescriptionId = itemDescriptionId,
                Name = name,
                Description = description,
                Type = type,
            }, transaction) > 0;
        }

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.ExecuteAsync(sql, new
        {
            Id = id,
            ItemDescriptionId = itemDescriptionId,
            Name = name,
            Description = description,
            Type = type,
        }) > 0;
    }
}
