namespace ApiServer.ApiResponses;

public class FinalizeTxnResponse
{
    public required Response response { get; set; }

    public class Response
    {
        public required string result { get; set; }
        public Params? @params { get; set; }
        public Error? error { get; set; }

        public class Params
        {
            public required string orderid { get; set; }
            public required string transid { get; set; }
        }
        
        public class Error
        {
            public required int errorcode { get; set; }
            public required string errordesc { get; set; }
        }
    }
}