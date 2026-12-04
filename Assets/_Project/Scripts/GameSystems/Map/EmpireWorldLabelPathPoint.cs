namespace BitCraft
{
    public struct EmpireWorldLabelPathPoint
    {
        public int X;
        public int Y;
        public string Character;
        public float Rotation;
        
        public EmpireWorldLabelPathPoint(int x, int y, string character, float rotation)
        {
            X = x;
            Y = y;
            Character = character;
            Rotation = rotation;
        }
    }
}