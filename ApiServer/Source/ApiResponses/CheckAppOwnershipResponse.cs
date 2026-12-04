namespace ApiServer.ApiResponses;

public class CheckAppOwnershipResponse
{
    public required AppOwnership? appownership { get; set; }
    public Error? error { get; set; }

    public class AppOwnership
    {
        public required bool ownsapp { get; set; }
        public required bool permanent { get; set; }
        public required string timestamp { get; set; }
        public required string timeexpires { get; set; }
        public required string ownersteamid { get; set; }
        public required bool sitelicense { get; set; }
        public required bool timedtrial { get; set; }
        public required bool usercanceled { get; set; }
        public required string result { get; set; }
    }

    public class Error
    {
        public required int errorcode { get; set; }
        public required string errordesc { get; set; }
    }
}