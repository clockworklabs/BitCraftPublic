using Dapper;
using Npgsql;

namespace ApiServer.Services.Persistence;

public class WebsiteUserRepository(NpgsqlDataSource dataSource)
{
    public async Task<int> InsertAsync(string? email, string? name, string? image = null, string? emailVerified = null)
    {
        const string sql = """
                           INSERT INTO bitcraftonline.website_user (email, name, image, "emailVerified")
                           VALUES(@Email, @Name, @Image, @EmailVerified)
                           ON CONFLICT (email) DO UPDATE
                           SET email = EXCLUDED.email -- No actual update; forces RETURNING to work
                           RETURNING id;
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.ExecuteScalarAsync<int>(sql, new
        {
            Email = email,
            Name = name,
            Image = image,
            EmailVerified = emailVerified
        });
    }

    public async Task UpdateEmail(int hubAccountId, string email)
    {
        const string sql = """
                           UPDATE bitcraftonline.website_user wu
                           SET email = @Email, name = @Email
                           FROM bitcraftonline.hub_account ha
                           WHERE ha.user_id = wu.id
                           AND ha.id = @HubAccountId;
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        await conn.ExecuteAsync(sql, new
        {
            HubAccountId = hubAccountId,
            Email = email,
        });
    }

    public async Task<int?> HubAccountIdFromEmail(string email)
    {
        const string sql = """
                           SELECT ha.id FROM bitcraftonline.hub_account ha
                               JOIN bitcraftonline.website_user wu ON ha.user_id = wu.id
                               WHERE wu.email = @Email;
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.ExecuteScalarAsync<int?>(sql, new { Email = email });
    }

    public async Task<string?> GetEmailFromHubAccountId(int hubAccountId)
    {
        const string sql = """
                           SELECT wu.email FROM bitcraftonline.website_user wu
                               JOIN bitcraftonline.hub_account ha ON ha.user_id = wu.id
                               WHERE ha.id = @HubAccountId;
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.ExecuteScalarAsync<string>(sql, new { HubAccountId = hubAccountId });
    }

    public async Task DeleteWebsiteUser(string email)
    {
        await using var conn = await dataSource.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();

        var args = new { Email = email };

        // delete hub_account (will not work if hub account has items)
        await conn.ExecuteAsync("""
            DELETE FROM bitcraftonline.hub_account ha
                USING bitcraftonline.website_user wu
                WHERE ha.user_id = wu.id
                AND wu.email = @Email;
            """, args, tx);

        // delete website user
        var userId = await conn.QuerySingleOrDefaultAsync<int?>("""
            DELETE FROM bitcraftonline.website_user wu
                WHERE wu.email = @Email 
            RETURNING wu.id
        """, args, tx);

        await tx.CommitAsync();
    }
}
