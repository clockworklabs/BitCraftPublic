using Unity.Mathematics;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Noise
{
    public struct X_NoiseData
    {
        public short Perm;
        public double2 PermGrad2;

        public X_NoiseData(short perm, double2 permGrad2)
        {
            Perm = perm;
            PermGrad2 = permGrad2;
        }
    }
}