using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BitCraft.Spacetime
{
    public partial class VaultState
    {
        public int GetCollectibleIdAtIndex(int index)
        {
            if (index < 0 || index >= Collectibles.Count)
            {
                return -1;
            }
            return Collectibles[index].Id;
        }

        public VaultCollectible GetCollectibleAtIndex(int index)
        {
            if (index < 0 || index >= Collectibles.Count)
            {
                return null;
            }
            return Collectibles[index];
        }

        public VaultCollectible GetCollectibleWithId(int id)
        {
            foreach (var col in Collectibles)
            {
                if (col.Id == id)
                {
                    return col;
                }
            }
            return null;
        }

        public static int GetEquipableBits()
        {
            return
                (1 << (int)CollectibleType.ClothesArms) +
                (1 << (int)CollectibleType.ClothesFeet) +
                (1 << (int)CollectibleType.ClothesHead) +
                (1 << (int)CollectibleType.ClothesBelt) +
                (1 << (int)CollectibleType.FaceAccessory) +
                (1 << (int)CollectibleType.FacialHair) +
                (1 << (int)CollectibleType.ClothesTorso) +
                (1 << (int)CollectibleType.ClothesLegs) +
                (1 << (int)CollectibleType.Title) +
                (1 << (int)CollectibleType.Crown) +
                (1 << (int)CollectibleType.Pet) +
                (1 << (int)CollectibleType.ClothesCape);
        }
    }
}