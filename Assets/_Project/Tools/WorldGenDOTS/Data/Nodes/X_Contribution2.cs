using BitCraft._Project.Tools.WorldGenDOTS.Data.Noise;
using Noise;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Nodes
{
    /// <summary>
    /// DOTS translation of <see cref="OpenSimplex.Contribution2"/>
    /// </summary>
    public struct X_Contribution2
    {
        public readonly double dx, dy;
        public readonly int xsb, ysb;

        public int Next;

        public X_Contribution2(double multiplier, int xsb, int ysb)
        {
            Next = -1;
            dx = -xsb - multiplier * X_Noise.SQUISH_2D;
            dy = -ysb - multiplier * X_Noise.SQUISH_2D;
            this.xsb = xsb;
            this.ysb = ysb;
        }
    }
}