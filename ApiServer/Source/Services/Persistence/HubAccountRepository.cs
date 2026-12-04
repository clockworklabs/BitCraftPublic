using Dapper;
using Npgsql;

namespace ApiServer.Services.Persistence;

public class HubAccountRepository(NpgsqlDataSource dataSource)
{
    public async Task<int> InsertAsync(string username, long? discordId = null, string? discordUsername = null, string? discordDisplayName = null, long? twitterId = null, string? twitterUsername = null, string? referralCode = null, int? referredByAccountId = null, DateTime? lastSignInAt = null, DateTime? firstBuyNowClickAt = null, int? userId = null, string? steamId = null, string? steamUsername = null, string? googleEmail = null)
    {
        const string sql = """
                           INSERT INTO bitcraftonline.hub_account (username, discord_id, discord_username, discord_display_name, twitter_id, twitter_username, referral_code, referred_by_account_id, last_sign_in_at, first_buy_now_click_at, user_id, steam_id, steam_username, google_email)
                           VALUES (@Username, @DiscordId, @DiscordUsername, @DiscordDisplayName, @TwitterId, @TwitterUsername, @ReferralCode, @ReferredByAccountId, @LastSignInAt, @FirstBuyNowClickAt, @UserId, @SteamId, @SteamUsername, @GoogleEmail)
                           RETURNING id;
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.QuerySingleOrDefaultAsync<int>(sql, new
        {
            Username = username,
            DiscordId = discordId,
            DiscordUsername = discordUsername,
            DiscordDisplayName = discordDisplayName,
            TwitterId = twitterId,
            TwitterUsername = twitterUsername,
            ReferralCode = referralCode,
            ReferredByAccountId = referredByAccountId,
            LastSignInAt = lastSignInAt,
            FirstBuyNowClickAt = firstBuyNowClickAt,
            UserId = userId,
            SteamId = steamId,
            SteamUsername = steamUsername,
            GoogleEmail = googleEmail
        });
    }


    public async Task<int?> GetAccountIdByEmailAsync(string email)
    {
        const string sql = """
                               SELECT ha.id
                               FROM bitcraftonline.hub_account ha
                               JOIN bitcraftonline.website_user wu ON ha.user_id = wu.id
                               WHERE wu.email = @Email;
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.QuerySingleOrDefaultAsync<int?>(sql, new { Email = email });
    }

    public async Task TransferAccountWithBalance(int sourceHubAccountId, int destHubAccountId)
    {
        await using var conn = await dataSource.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();

        var args = new { Source = sourceHubAccountId, Destination = destHubAccountId };

        // 1) lock accounts in stable order
        await conn.ExecuteAsync("""
            SELECT id
            FROM bitcraftonline.hub_account
            WHERE id IN (@Source, @Destination)
            ORDER BY id
            FOR UPDATE;
            """, args, tx);

        // 2) move balances (add into destination)
        await conn.ExecuteAsync("""
            INSERT INTO bitcraftonline.account_item_balances (account_id, item_id, balance)
            SELECT
                @Destination AS account_id,
                b.item_id,
                b.balance
            FROM bitcraftonline.account_item_balances b
            WHERE b.account_id = @Source
            ON CONFLICT (account_id, item_id)
            DO UPDATE
            SET balance = bitcraftonline.account_item_balances.balance + EXCLUDED.balance;
            """, args, tx);

        // 3) delete source balances
        await conn.ExecuteAsync("""
            DELETE FROM bitcraftonline.account_item_balances
            WHERE account_id = @Source;
            """, args, tx);

        // 4) Delete existing account_identifier entry for destination account.
        // This can happen if a user that logged in with steam also tries to login
        // with email later rather than going through the linking step
        await conn.ExecuteAsync("""
            DELETE from bitcraft_beta.account_identifiers
            WHERE hub_account_id = @Destination AND steam_id is NULL
            """, args, tx);

        // 5) update identifiers
        await conn.ExecuteAsync("""
            UPDATE bitcraft_beta.account_identifiers
            SET hub_account_id = @Destination
            WHERE hub_account_id = @Source;
            """, args, tx);
            
        await tx.CommitAsync();
    }
}