namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Pathfinding
{
    public struct X_PathNode
    {
        public bool HasParent => ParentCoord >= 0;

        public int Coord;
        public int GScore;

        // public IPriorityQueueHandle<Node> Handle;
        public int HScore;
        public int ParentCoord;
        public int FScore;

        public X_PathNode(int hScore, int coord)
        {
            GScore = int.MaxValue;
            HScore = hScore;
            FScore = hScore;
            Coord = coord;
            // Handle = null;
            ParentCoord = -1;//default;
        }

        public override int GetHashCode()
        {
            return Coord.GetHashCode();
        }

    }
}