using Dapper;
using Npgsql;

namespace ApiServer.Services.Persistence;

public class ClientDisconnectReportsRepository(NpgsqlDataSource dataSource)
{
    public async Task InsertAsync(
        DateTimeOffset occurredAt,
        string? identity,
        string? ip,
        string error,
        string? errorDetail,
        int? closeCode,
        int? nativeErrorCode,
        int? hresult,
        string? moduleName,
        string? platform,
        int buildNumber,
        double? connectionDurationSeconds,
        string? internetReachability,
        bool reportedAfterReconnect)
    {
        const string sql = """
                           INSERT INTO bitcraft_beta.client_disconnect_reports
                               (occurred_at, identity, ip, error, error_detail, close_code, native_error_code, hresult, module_name, platform, build_number, connection_duration_seconds, internet_reachability, reported_after_reconnect)
                           VALUES (@OccurredAt, @Identity, cast(@Ip as inet), @Error, @ErrorDetail, @CloseCode, @NativeErrorCode, @Hresult, @ModuleName, @Platform, @BuildNumber, @ConnectionDurationSeconds, @InternetReachability, @ReportedAfterReconnect)
                           """;

        await using var conn = await dataSource.OpenConnectionAsync();
        await conn.ExecuteAsync(sql, new
        {
            OccurredAt = occurredAt,
            Identity = identity,
            Ip = ip,
            Error = error,
            ErrorDetail = errorDetail,
            CloseCode = closeCode,
            NativeErrorCode = nativeErrorCode,
            Hresult = hresult,
            ModuleName = moduleName,
            Platform = platform,
            BuildNumber = buildNumber,
            ConnectionDurationSeconds = connectionDurationSeconds,
            InternetReachability = internetReachability,
            ReportedAfterReconnect = reportedAfterReconnect
        });
    }
}
