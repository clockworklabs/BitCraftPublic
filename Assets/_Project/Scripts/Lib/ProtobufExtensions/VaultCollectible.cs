using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BitCraft.Spacetime
{
    public partial class VaultCollectible
    {
        public class IdComparer : IEqualityComparer<VaultCollectible>
        {
            public bool Equals(VaultCollectible x, VaultCollectible y)
            {
                if (ReferenceEquals(x, y)) return true;
                if (ReferenceEquals(x, null)) return false;
                if (ReferenceEquals(y, null)) return false;
                if (x.GetType() != y.GetType()) return false;
                return x.Id == y.Id;
            }

            public int GetHashCode(VaultCollectible obj)
            {
                return obj.Id.GetHashCode();
            }
        }

        public CollectibleDesc CollectibleDefinition => CollectibleDesc.Get(Id);

        private static HashSet<string> MeshNames = new HashSet<string>();

        public static void Init()
        {
            MeshNames.Clear();
            foreach (var c in CollectibleDesc.Enumerator)
            {
                MeshNames.Add(c.ModelAssetName);
            }
        }

        public static bool DoesClothingMeshExist(string meshName) => MeshNames.Contains(meshName);
    }
}