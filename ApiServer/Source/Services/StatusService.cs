using ApiServer.Auth;
using BitCraft.Global;

namespace ApiServer.Services;

public class StatusService(GlobalModuleService globalModuleService, IAuthTokenValidator authTokenValidator)
{
    public async Task<IResult> CanSignIn(string authToken, string platform, uint buildNumber)
    {
        var identity = await authTokenValidator.GetVerifiedIdentityAsync(authToken);
        if (string.IsNullOrEmpty(identity))
        {
            return Results.StatusCode(StatusCodes.Status401Unauthorized);
        }

        if (globalModuleService.HasRole(identity, Role.Gm))
        {
            return Results.Ok();
        }

        if (globalModuleService.Connection.Db.RegionSignInParameters.Iter().All(x => x.IsSigningInBlocked))
        {
            return Results.Problem("Servers are unavailable at this time, please try again later.", statusCode: StatusCodes.Status400BadRequest);
        }

        var minimumClientVersion = globalModuleService.Connection.Db.MinimumClientVersion.Platform.Filter(platform).FirstOrDefault()?.BuildNumber ?? 0;
        if (buildNumber < minimumClientVersion)
        {
            return Results.Problem("Your game is out of date, please update it and try again.", statusCode: StatusCodes.Status400BadRequest);
        }

        return Results.Ok();
    }
}