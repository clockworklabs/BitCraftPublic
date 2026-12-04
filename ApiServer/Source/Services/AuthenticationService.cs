using System.Text.RegularExpressions;
using ApiServer.Auth;
using ApiServer.Config;
using ApiServer.Services.Persistence;
using BitCraft.Global;
using Microsoft.Extensions.Options;
using SendGrid;
using SendGrid.Helpers.Mail;

namespace ApiServer.Services;

public class AuthenticationService(
    IOptions<AppSettings> appSettings,
    ILogger<AuthenticationService> logger,
    SpacetimeService spacetimeService,
    GlobalModuleService globalModuleService,
    IAuthTokenValidator authTokenValidator,
    ISendGridClient? sendGridClient = null,
    EmailAccessCodeRepository? emailAccessCodeRepository = null,
    AccountIdentifierRepository? accountIdentifierRepository = null,
    DeletedAccountIdentifierRepository? deletedAccountIdentifierRepository = null,
    LocalJsonService? localJsonService = null,
    HubAccountRepository? hubAccountRepository = null,
    WebsiteUserRepository? websiteUserRepository = null,
    SteamService? steamService = null,
    AccountItemBalancesRepository? accountItemBalancesRepository = null)
{
    private static string GenerateAccessCode(int length)
    {
        const string characters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var result = new char[length];

        for (var i = 0; i < length; i++)
        {
            result[i] = characters[Random.Shared.Next(characters.Length)];
        }

        return new string(result);
    }

    private async Task GrantNewAccountRewards(int hubAccountId, ulong steamId)
    {
        if (await deletedAccountIdentifierRepository!.Exists(steamId))
        {
            return;
        }

        await accountItemBalancesRepository!.InsertBalanceAsync(hubAccountId, AccountItemBalancesRepository.AwakenedTitleId, 1);
    }

    public async Task<IResult> RequestAccessCode(string email)
    {
        if (!appSettings.Value.EnableEmailAuthentication)
        {
            return Results.Ok();
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return Results.BadRequest($"The '{nameof(email)}' parameter cannot be empty");
        }

        email = email.ToLowerInvariant();
        if (!EmailUtil.IsValid(email))
        {
            return Results.BadRequest("Invalid email address");
        }

        var accessCode = GenerateAccessCode(6);

        await emailAccessCodeRepository!.InsertAsync(email, accessCode);

        var message = new SendGridMessage
        {
            From = new EmailAddress(appSettings.Value.SenderEmailAddress, "BitCraft - Clockwork Labs"),
            ReplyTo = new EmailAddress(appSettings.Value.SenderEmailAddress),
            TemplateId = "d-2c7a77debeca4a418564f720b411f877",
        };
        message.AddTo(email);
        message.SetTemplateData(new
        {
            recipient_email = email,
            access_code = accessCode,
            year = DateTime.Now.Year,
            company_name = "Clockwork Labs, Inc."
        });

        var response = await sendGridClient!.SendEmailAsync(message);
        if (!response.IsSuccessStatusCode)
        {
            return Results.Problem("Failed to send email with access code", statusCode: (int)response.StatusCode);
        }

        return Results.Ok();
    }

    public async Task<IResult> Authenticate(string email, string accessCode)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return Results.BadRequest($"The '{nameof(email)}' parameter cannot be empty");
        }

        email = email.ToLowerInvariant();
        int? hubAccountId = null;

        if (appSettings.Value.EnablePostgres)
        {
            if (string.IsNullOrWhiteSpace(accessCode))
            {
                return Results.BadRequest($"The '{nameof(accessCode)}' parameter cannot be empty");
            }

            var storedAccessCode = await emailAccessCodeRepository!.GetAccessCodeAsync(email);
            if (accessCode != storedAccessCode)
            {
                return Results.Problem("Access code is invalid", statusCode: StatusCodes.Status401Unauthorized);
            }

            hubAccountId = await hubAccountRepository!.GetAccountIdByEmailAsync(email);
            if (hubAccountId.HasValue)
            {
                var storedAuthToken = await accountIdentifierRepository!.GetAuthTokenAsync(hubAccountId.Value);
                if (!string.IsNullOrEmpty(storedAuthToken))
                {
                    await emailAccessCodeRepository.DeleteAsync(email);
                    Metrics.ExistingUsers.Inc();
                    return Results.Ok(storedAuthToken);
                }
            }
        }
        else if (localJsonService!.TryGetIdentity(email, out _, out var storedAuthToken))
        {
            Metrics.ExistingUsers.Inc();
            return Results.Ok(storedAuthToken);
        }

        var (identity, authToken) = await spacetimeService.GetIdentity();
        if (string.IsNullOrEmpty(identity) || string.IsNullOrEmpty(authToken))
        {
            return Results.Problem("Unable to get new Identity from SpacetimeDB", statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        if (appSettings.Value.EnablePostgres)
        {
            if (!hubAccountId.HasValue)
            {
                var websiteUserId = await websiteUserRepository!.InsertAsync(email, email);
                hubAccountId = await hubAccountRepository!.InsertAsync(email, userId: websiteUserId);
            }

            await accountIdentifierRepository!.InsertAsync(hubAccountId.Value, identity, authToken, null);
            await emailAccessCodeRepository!.DeleteAsync(email);
        }
        else
        {
            await localJsonService!.AddIdentityAsync(email, identity, authToken);
        }

        if (email.EndsWith("@clockworklabs.io"))
        {
            await globalModuleService.SetRoleAsync(identity, Role.SkipQueue);
        }

        Metrics.NewUsers.Inc();
        return Results.Ok(authToken);
    }

    public async Task<IResult> AuthenticateWithoutEmail(string authTicket)
    {
        if (string.IsNullOrWhiteSpace(authTicket))
        {
            return Results.BadRequest($"The '{nameof(authTicket)}' parameter cannot be empty");
        }

        if (!appSettings.Value.EnablePostgres || !appSettings.Value.EnableSteamAuthentication)
        {
            logger.LogError("AuthenticateWithoutEmail requires Postgres and Steam Authentication to be enabled");
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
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

        var (_, _, storedAuthToken) = await accountIdentifierRepository!.GetHubAccountIdAndIdentityAndAuthToken(steamId.Value);
        if (storedAuthToken != null)
        {
            Metrics.ExistingUsers.Inc();
            return Results.Ok(storedAuthToken);
        }

        var (identity, authToken) = await spacetimeService.GetIdentity();
        if (string.IsNullOrEmpty(identity) || string.IsNullOrEmpty(authToken))
        {
            return Results.Problem("Unable to get new Identity from SpacetimeDB", statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        var steamIdString = steamId.Value.ToString();
        var websiteUserId = await websiteUserRepository!.InsertAsync(steamIdString, steamIdString);
        var hubAccountId = await hubAccountRepository!.InsertAsync(steamIdString, userId: websiteUserId);
        await accountIdentifierRepository.InsertAsync(hubAccountId, identity, authToken, steamId);
        await GrantNewAccountRewards(hubAccountId, steamId.Value);

        Metrics.NewUsers.Inc();
        return Results.Ok(authToken);
    }

    public async Task<IResult> AuthenticateSteam(string email, string authTicket)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return Results.BadRequest($"The '{nameof(email)}' parameter cannot be empty");
        }

        email = email.ToLowerInvariant();
        string? identity;

        if (appSettings.Value.EnablePostgres)
        {
            var hubAccountId = await hubAccountRepository!.GetAccountIdByEmailAsync(email);
            if (!hubAccountId.HasValue)
            {
                // email could actually be steam id
                if (ulong.TryParse(email, out var steamId))
                {
                    (hubAccountId,_,_) = await accountIdentifierRepository!.GetHubAccountIdAndIdentityAndAuthToken(steamId);
                }

                if (!hubAccountId.HasValue)
                {
                    return Results.Problem("Email must be validated with an access code first.", statusCode: StatusCodes.Status401Unauthorized);
                }
            }

            identity = await accountIdentifierRepository!.GetIdentityAsync(hubAccountId.Value);
            if (identity == null)
            {
                return Results.Problem("Email must be validated with an access code first.", statusCode: StatusCodes.Status401Unauthorized);
            }

            if (appSettings.Value.EnableSteamAuthentication && !globalModuleService.HasRole(identity, Role.Gm))
            {
                if (string.IsNullOrWhiteSpace(authTicket))
                {
                    return Results.BadRequest($"The '{nameof(authTicket)}' parameter cannot be empty");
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

                var storedHubAccountId = await accountIdentifierRepository.GetHubAccountId(steamId.Value);
                if (storedHubAccountId.HasValue && storedHubAccountId.Value != hubAccountId.Value)
                {
                    return Results.Conflict("This steam account is already linked to a different email");
                }

                var (storedSteamId, hasUpdated) = await accountIdentifierRepository.GetOrUpdateSteamIdAsync(hubAccountId.Value, steamId.Value);
                if (storedSteamId != steamId)
                {
                    return Results.Conflict("This email is already linked to a different steam account");
                }

                if (hasUpdated)
                {
                    await GrantNewAccountRewards(hubAccountId.Value, steamId.Value);
                }
            }
        }
        else if (!localJsonService!.TryGetIdentity(email, out identity, out _))
        {
            return Results.Problem("Unable to get Identity by email, did you Authenticate first?", statusCode: StatusCodes.Status401Unauthorized);
        }

        if (!await globalModuleService.AuthenticateAsync(identity))
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        return Results.Ok();
    }

    public async Task<IResult> Impersonate(string authToken, string email)
    {
        if (!appSettings.Value.EnablePostgres)
        {
            return Results.StatusCode(StatusCodes.Status501NotImplemented);
        }

        if (string.IsNullOrWhiteSpace(authToken))
        {
            return Results.BadRequest($"The '{nameof(authToken)}' parameter cannot be empty");
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return Results.BadRequest($"The '{nameof(email)}' parameter cannot be empty");
        }

        email = email.ToLowerInvariant();

        var identity = await authTokenValidator.GetVerifiedIdentityAsync(authToken);
        if (string.IsNullOrEmpty(identity) || !globalModuleService.HasRole(identity, Role.Gm))
        {
            return Results.StatusCode(StatusCodes.Status401Unauthorized);
        }

        var hubAccountId = await hubAccountRepository!.GetAccountIdByEmailAsync(email);
        if (!hubAccountId.HasValue)
        {
            return Results.Problem("Failed to get HUB account id by email");
        }

        var impersonatedIdentity = await accountIdentifierRepository!.GetIdentityAsync(hubAccountId.Value);
        if (string.IsNullOrEmpty(impersonatedIdentity))
        {
            return Results.Problem("Failed to get identity by HUB account id");
        }

        if (globalModuleService.HasRole(impersonatedIdentity, Role.Partner))
        {
            return Results.Problem("Impersonating an identity with an elevated role is not allowed");
        }

        var impersonatedAuthToken = await accountIdentifierRepository.GetAuthTokenAsync(hubAccountId.Value);
        if (string.IsNullOrEmpty(impersonatedAuthToken))
        {
            return Results.Problem("Failed to get authToken by HUB account id");
        }

        if (!await globalModuleService.AuthenticateAsync(impersonatedIdentity))
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        return Results.Ok(impersonatedAuthToken);
    }
}
