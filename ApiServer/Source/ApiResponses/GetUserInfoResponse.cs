namespace ApiServer.ApiResponses;

public class GetUserInfoResponse
{
    public required Response response { get; set; }

    public class Response
    {
        public required string result { get; set; }
        public Params? @params { get; set; }
        public Error? error { get; set; }

        public class Params
        {
            public required string state { get; set; }
            public required string country { get; set; }
            public required string currency { get; set; }
            public required string status { get; set; }
        }

        public class Error
        {
            public required string errorcode { get; set; }
            public required string errordesc { get; set; }
        }
    }
}
