using ApiServer.Config;
using ApiServer.Services.Persistence;
using Microsoft.Extensions.Options;
using SpacetimeDB;

namespace ApiServer.Services;

public class WebsiteUserService(
    IOptions<AppSettings> appSettings,
    ILogger<AuthenticationService> logger,
    EmailAccessCodeRepository? emailAccessCodeRepository = null,
    AccountIdentifierRepository? accountIdentifierRepository = null,
    WebsiteUserRepository? websiteUserRepository = null,
    AccountItemBalancesRepository? accountItemBalancesRepository = null,
    HubAccountRepository? hubAccountRepository = null,
    SteamService? steamService = null)
{

    private bool EmailIsSteamId(string? email)
    {
        return email != null && ulong.TryParse(email, out var _);
    }

    private async Task<bool> IsDummyOrEmptyAccount(string? email, string? identity)
    {
        if (EmailIsSteamId(email))
        {
            return true;
        }

        if (identity != null)
        {
            var currentBalances = await accountItemBalancesRepository!.GetBalancesAsync(identity);
            return !currentBalances.Any();
        }

        return false;
    }

    public async Task<IResult> ChangeEmail(string email, string accessCode, string authTicket)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return Results.BadRequest($"The '{nameof(email)}' parameter cannot be empty");
        }

        if (string.IsNullOrWhiteSpace(accessCode))
        {
            return Results.BadRequest($"The '{nameof(accessCode)}' parameter cannot be empty");
        }

        if (string.IsNullOrWhiteSpace(authTicket))
        {
            return Results.BadRequest($"The '{nameof(authTicket)}' parameter cannot be empty");
        }

        if (!appSettings.Value.EnablePostgres || !appSettings.Value.EnableSteamAuthentication)
        {
            logger.LogError("AuthenticateWithoutEmail requires Postgres and Steam Authentication to be enabled");
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        email = email.ToLowerInvariant().Trim();
        if (!EmailUtil.IsValid(email))
        {
            return Results.BadRequest("Invalid email address");
        }

        var storedAccessCode = await emailAccessCodeRepository!.GetAccessCodeAsync(email);
        if (accessCode != storedAccessCode)
        {
            return Results.Problem("Access code is invalid", statusCode: StatusCodes.Status401Unauthorized);
        }

        var steamId = await steamService!.ValidateAuthTicket(authTicket);
        if (!steamId.HasValue)
        {
            return Results.Problem("Invalid Steam AuthTicket", statusCode: StatusCodes.Status401Unauthorized);
        }

        if (!await steamService.HasAppOwnership(steamId.Value))
        {
            return Results.Problem("Steam account does not own the game", statusCode: StatusCodes.Status401Unauthorized);
        }

        var (hubAccountId, identity, _) = await accountIdentifierRepository!.GetHubAccountIdAndIdentityAndAuthToken(steamId.Value);
        if (!hubAccountId.HasValue)
        {
            return Results.Problem("Steam account is not linked to any hub account yet", statusCode: StatusCodes.Status400BadRequest);
        }

        var newHubAccountId = await websiteUserRepository!.HubAccountIdFromEmail(email);

        // If source and destination accounts are the same then we don't need to do anything
        if (hubAccountId == newHubAccountId)
        {
            return Results.Ok();
        }

        if (newHubAccountId != null)
        {
            // check if the current account is empty or a dummy account
            var currentEmail = await websiteUserRepository.GetEmailFromHubAccountId(hubAccountId.Value);
            if (!await IsDummyOrEmptyAccount(currentEmail, identity))
            {
                return Results.Problem($"Transferring account: {currentEmail} -> {email} can only done with a support ticket.", statusCode: StatusCodes.Status400BadRequest);
            }
            // If the current account is a dummy account or has no items, transfer balances to
            // new account (for dummy account) and update the account id in account identifiers
            await hubAccountRepository!.TransferAccountWithBalance(hubAccountId.Value, newHubAccountId.Value);

            if (EmailIsSteamId(currentEmail))
            {
                await websiteUserRepository.DeleteWebsiteUser(currentEmail!);
            }
            return Results.Ok();
        }

        // The new email doesn't have account yet, simply update the current account's email
        try
        {
            await websiteUserRepository!.UpdateEmail(hubAccountId.Value, email);
        }
        catch
        {
            return Results.Problem("Failed to update email.", statusCode: StatusCodes.Status500InternalServerError);
        }

        return Results.Ok();
    }
}