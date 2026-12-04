namespace ApiServer.ApiRequests;

public class ClientDisconnectReportRequest
{
    public long OccurredAtUnixMs { get; set; }
    public string? Identity { get; set; }
    public string? Error { get; set; }
    public string? ErrorDetail { get; set; }
    public int? CloseCode { get; set; }
    public int? NativeErrorCode { get; set; }
    public int? HResult { get; set; }
    public string? ModuleName { get; set; }
    public string? Platform { get; set; }
    public uint BuildNumber { get; set; }
    public double? ConnectionDurationSeconds { get; set; }
    public string? InternetReachability { get; set; }
    public bool ReportedAfterReconnect { get; set; }
}
