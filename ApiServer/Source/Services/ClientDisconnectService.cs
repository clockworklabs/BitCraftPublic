using System.Net;
using System.Text.RegularExpressions;
using ApiServer.ApiRequests;
using ApiServer.Services.Persistence;

namespace ApiServer.Services;

public partial class ClientDisconnectService(ClientDisconnectReportsRepository repository)
{
    //Clients report the time the disconnect happened using their own clock, which can be skewed or nonsensical.
    //Anything outside this window falls back to the server receive time (the reported_after_reconnect flag
    //still marks reports that were queued client-side because the original send failed).
    private static readonly TimeSpan MaxReportAge = TimeSpan.FromDays(7);
    private static readonly TimeSpan MaxReportClockSkew = TimeSpan.FromMinutes(10);

    public async Task<IResult> Report(HttpContext context, ClientDisconnectReportRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Error))
        {
            return Results.BadRequest();
        }

        var now = DateTimeOffset.UtcNow;
        var occurredAt = now;
        if (request.OccurredAtUnixMs > 0)
        {
            var reported = DateTimeOffset.FromUnixTimeMilliseconds(request.OccurredAtUnixMs);
            if (reported > now - MaxReportAge && reported < now + MaxReportClockSkew)
            {
                occurredAt = reported;
            }
        }

        await repository.InsertAsync(
            occurredAt,
            Truncate(request.Identity, 128),
            GetClientIp(context),
            Truncate(request.Error, 256)!,
            Truncate(request.ErrorDetail, 2048),
            request.CloseCode,
            request.NativeErrorCode,
            request.HResult,
            Truncate(request.ModuleName, 128),
            Truncate(request.Platform, 64),
            (int)Math.Min(request.BuildNumber, int.MaxValue),
            request.ConnectionDurationSeconds,
            Truncate(request.InternetReachability, 32),
            request.ReportedAfterReconnect);

        Metrics.ClientDisconnectReports.WithLabels(MetricLabel(request.Error), CodeLabel(request.CloseCode), CodeLabel(request.NativeErrorCode)).Inc();

        return Results.Ok();
    }

    private static string? GetClientIp(HttpContext context)
    {
        //We run behind the nginx ingress, so the real client address is in X-Forwarded-For
        var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwardedFor))
        {
            var firstHop = forwardedFor.Split(',')[0].Trim();
            if (IPAddress.TryParse(firstHop, out var forwardedIp))
            {
                return forwardedIp.ToString();
            }
        }

        return context.Connection.RemoteIpAddress?.ToString();
    }

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        return value.Length <= maxLength ? value : value[..maxLength];
    }

    //Error strings become a Prometheus label, so restrict them to a sane charset/length to avoid cardinality abuse
    private static string MetricLabel(string error) => MetricLabelRegex().IsMatch(error) ? error : "other";

    //Codes are client-supplied ints, so clamp them to a plausible range to bound label cardinality
    //(covers WebSocket close codes 1000-4999 and OS socket error codes, e.g. 54 on macOS / 10054 on Windows)
    private static string CodeLabel(int? code) => code switch
    {
        null => "none",
        >= 0 and <= 65535 => code.Value.ToString(),
        _ => "other"
    };

    [GeneratedRegex("^[A-Za-z0-9_]{1,64}$")]
    private static partial Regex MetricLabelRegex();
}
