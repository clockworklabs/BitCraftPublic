namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Pathfinding
{
    public struct X_PathNodeEdge
    {
        private int _distance;
        public int Distance => _distance;

        private int _value;
        public int Value => _value;

        public X_PathNodeEdge(int distance, int value)
        {
            _distance = distance;
            _value = value;
        }
    }
}