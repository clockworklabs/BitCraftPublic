using BitCraft.WorldGeneration_4_0;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions
{
    public struct X_Lake
    {
        private int _minCircumference;
        public int MinCircumference => _minCircumference;

        private int _borderCount;
        public int BorderCount => _borderCount;

        // private int _borderStartIndex;
        // public int BorderStartIndex => _borderStartIndex;

        private int _id;
        public int Id => _id;

        public void SetId(int id)
        {
            _id = id;
        }

        public X_Lake(int id, WorldGraph.Lake lake)
        {
            _id = id;
            _minCircumference = lake.MinCircumference;
            _borderCount = 0;
            // _borderStartIndex = -1;
        }

        public void SetMinCircumference(int minCirc)
        {
            _minCircumference = minCirc;
        }

        // public void SetBorderStartIndex(int index)
        // {
        //     _borderStartIndex = index;
        // }

        public void IncrementBorderCount()
        {
            _borderCount++;
        }

        public void SetBorderCount(int lakeBorderCount)
        {
            _borderCount = lakeBorderCount;
        }
    }
}