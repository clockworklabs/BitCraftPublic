using Dapper;
using Npgsql;

namespace ApiServer.Services.Persistence;

public class EmailAccessCodeRepository(NpgsqlDataSource dataSource, ILogger<EmailAccessCodeRepository> logger)
{
    public async Task InsertAsync(string email, string accessCode)
    {
        const string sql = """
                           INSERT INTO bitcraft_beta.email_access_code (email, access_code)
                           VALUES (@Email, @AccessCode)
                           ON CONFLICT (email) DO UPDATE
                           SET access_code = EXCLUDED.access_code
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        await conn.ExecuteAsync(sql, new
        {
            Email = email,
            AccessCode = accessCode
        });
    }

    public async Task DeleteAsync(string email)
    {
        const string sql = """
                           DELETE FROM bitcraft_beta.email_access_code
                           WHERE email = @Email;
                           """;

        try
        {
            await using var conn = await dataSource.OpenConnectionAsync();
            await conn.ExecuteAsync(sql, new { Email = email });
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to delete access code by email");
        }
    }

    public async Task<string?> GetAccessCodeAsync(string email)
    {
        const string sql = """
                           SELECT access_code
                           FROM bitcraft_beta.email_access_code
                           WHERE email = @Email
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.QuerySingleOrDefaultAsync<string?>(sql, new { Email = email });
    }
}