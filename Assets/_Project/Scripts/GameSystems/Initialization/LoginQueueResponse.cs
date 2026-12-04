namespace BitCraft
{
    public class LoginQueueResponse
    {
        public int MaxNumberUsers { get; set; }
        public int CurrentInGameUsers { get; set; }
        public int PositionInQueue { get; set; }
        public bool CanSignIn { get; set; }
    }
}