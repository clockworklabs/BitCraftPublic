using ApiServer.Auth;
using ApiServer.Config;
using ApiServer.Services;
using ApiServer.Services.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SendGrid.Extensions.DependencyInjection;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);

#region AppSettings

builder.Configuration.SetBasePath($"{Directory.GetCurrentDirectory()}/Config");
builder.Configuration.AddJsonFile("appsettings.json", false);
builder.Configuration.AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", true);
builder.Configuration.AddEnvironmentVariables();
builder.Configuration.AddCommandLine(args);
builder.Services.AddOptionsWithValidateOnStart<AppSettings>().Bind(builder.Configuration).ValidateDataAnnotations();
builder.Services.AddSingleton<IValidateOptions<AppSettings>, AppSettingsValidator>();

#endregion

#region Services

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();
}

builder.Services.AddHttpClient();
builder.Services.AddSingleton<IAuthTokenValidator, AuthTokenValidator>();
builder.Services.AddScoped<AuthenticationService>();
builder.Services.AddSingleton<GlobalModuleService>();
builder.Services.AddHostedService(provider => provider.GetRequiredService<GlobalModuleService>());
builder.Services.AddSingleton<SpacetimeService>();
builder.Services.AddHttpClient<SpacetimeService>();
builder.Services.AddScoped<ConfigService>();
builder.Services.AddScoped<StatusService>();
builder.Services.AddScoped<WebsiteUserService>();
builder.Services.AddHttpClient<SupportPortalService>();

var appSettings = builder.Configuration.Get<AppSettings>()!;
if (appSettings.EnableEmailAuthentication)
{
    builder.Services.AddSendGrid(options => options.ApiKey = appSettings.SendGridApiKey);
}

if (appSettings.EnablePostgres)
{
    builder.Services.AddNpgsqlDataSource(appSettings.PostgresConnectionString!);
    builder.Services.AddScoped<AccountIdentifierRepository>();
    builder.Services.AddScoped<DeletedAccountIdentifierRepository>();
    builder.Services.AddScoped<EmailAccessCodeRepository>();
    builder.Services.AddScoped<SteamMicrotransactionsRepository>();
    builder.Services.AddScoped<AccountIdentifierRepository>();
    builder.Services.AddScoped<AccountItemBalancesRepository>();
    builder.Services.AddScoped<AccountItemDescriptionsRepository>();
    builder.Services.AddScoped<StagedPremiumPurchasesRepository>();
    builder.Services.AddScoped<HubAccountRepository>();
    builder.Services.AddScoped<WebsiteUserRepository>();
    builder.Services.AddScoped<ClientDisconnectReportsRepository>();
    builder.Services.AddScoped<ClientDisconnectService>();

    if (appSettings.EnableHubItemGranting)
    {
        builder.Services.AddSingleton<GrantHubItemsService>();
        builder.Services.AddHostedService(provider => provider.GetRequiredService<GrantHubItemsService>());
    }

    if (appSettings.EnablePremiumPurchaseProcessing)
    {
        builder.Services.AddSingleton<PremiumPurchaseService>();
        builder.Services.AddHostedService(provider => provider.GetRequiredService<PremiumPurchaseService>());
    }
}
else
{
    builder.Services.AddSingleton<LocalJsonService>();
}

if (appSettings.EnableSteamAuthentication || appSettings.EnableSteamMicrotransactions)
{
    builder.Services.AddScoped<SteamService>();
}

if (appSettings.EnableSteamMicrotransactions)
{
    builder.Services.AddScoped<HexiteExchangeService>();
}

#endregion

var app = builder.Build();
app.UseRouting();
app.UseHttpMetrics();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

#region Endpoints

#pragma warning disable ASP0014
app.UseEndpoints(endpoints => endpoints.MapMetrics()); //Prometheus endpoint
#pragma warning restore ASP0014

app.MapGet("config-get", ([FromServices] ConfigService configService) => configService.Get())
    .WithName("ConfigGet")
    .WithOpenApi();

app.MapGet("global-module/get-connection-info", async ([FromServices] GlobalModuleService globalModuleService) => await globalModuleService.GetConnectionInfo())
    .WithName("GetConnectionInfo")
    .WithOpenApi();

app.MapGet("status/can-sign-in", async (string authToken, string platform, uint buildNumber, StatusService statusService) => await statusService.CanSignIn(authToken, platform, buildNumber))
    .WithName("CanSignIn")
    .WithOpenApi();

app.MapPost("authentication/request-access-code", async (string email, AuthenticationService authenticationService) => await authenticationService.RequestAccessCode(email))
    .WithName("RequestAccessCode")
    .WithOpenApi();

app.MapPost("authentication/authenticate", async (string email, string accessCode, AuthenticationService authenticationService) => await authenticationService.Authenticate(email, accessCode))
    .WithName("Authenticate")
    .WithOpenApi();

app.MapPost("authentication/authenticate-without-email", async (string authTicket, AuthenticationService authenticationService) => await authenticationService.AuthenticateWithoutEmail(authTicket))
    .WithName("AuthenticateWithoutEmail")
    .WithOpenApi();

app.MapPost("authentication/authenticate-steam", async (string email, string authTicket, AuthenticationService authenticationService) => await authenticationService.AuthenticateSteam(email, authTicket))
    .WithName("AuthenticateSteam")
    .WithOpenApi();

app.MapPost("authentication/impersonate", async (string authToken, string email, AuthenticationService authenticationService) => await authenticationService.Impersonate(authToken, email))
    .WithName("Impersonate")
    .WithOpenApi();

app.MapPost("hexite-exchange/item-purchase-start", async (string authToken, int itemId, string language, HexiteExchangeService hexiteExchangeService) => await hexiteExchangeService.ItemPurchaseStart(authToken, itemId, language))
    .WithName("ItemPurchaseStart")
    .WithOpenApi();

app.MapPost("hexite-exchange/item-purchase-finish", async (ulong orderId, bool hasAuthorized, HexiteExchangeService hexiteExchangeService) => await hexiteExchangeService.ItemPurchaseFinish(orderId, hasAuthorized))
    .WithName("ItemPurchaseFinish")
    .WithOpenApi();

app.MapPost("website-user/update-email", async (string email, string accessCode, string authTicket, WebsiteUserService websiteUserService) => await websiteUserService.ChangeEmail(email, accessCode, authTicket))
    .WithName("UpdateEmail")
    .WithOpenApi();

app.MapGet("support-portal/get-url", async (string? authToken, SupportPortalService supportPortalService) => await supportPortalService.GetUrl(authToken))
    .WithName("GetSupportPortalUrl")
    .WithOpenApi();

if (appSettings.EnablePostgres)
{
    app.MapPost("client-disconnect/report", async ([FromBody] ApiServer.ApiRequests.ClientDisconnectReportRequest request, HttpContext context, ClientDisconnectService clientDisconnectService) => await clientDisconnectService.Report(context, request))
        .WithName("ReportClientDisconnect")
        .WithOpenApi();
}

#endregion

#region Unhandled Exception Handling

var npgsqlExceptionCount = 0;
var lockObject = new object();

app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (Exception ex)
    {
        var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Unhandled exception");

        if (ex is Npgsql.NpgsqlException && ex.ToString().Contains("The connection pool has been exhausted"))
        {
            lock (lockObject)
            {
                npgsqlExceptionCount++;
                if (npgsqlExceptionCount == 10)
                {
                    //Usually we can't recover from this exception, so restarting the process is the best way to handle it 
                    logger.LogError("Postgres connection pool has been exhausted. Connections are likely being leaked somewhere. Restarting API server after {NpgsqlExceptionCount} errors to hopefully free up connections...", npgsqlExceptionCount);
                    Thread.Sleep(500); //Wait a bit for in-flight transactions to finish
                    Environment.Exit(6);
                }
            }
        }

        context.Response.StatusCode = 500;
        context.Response.ContentType = "application/problem+json";

        var problem = new ProblemDetails
        {
            Title = "Internal Server Error",
            Status = 500,
            Detail = "An unexpected error occurred. Please try again later."
        };

        await context.Response.WriteAsJsonAsync(problem);
    }
});

#endregion

#region Application Shutdown

var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();

lifetime.ApplicationStopping.Register(() =>
{
    Environment.Exit(1);
});

#endregion

app.Run();
