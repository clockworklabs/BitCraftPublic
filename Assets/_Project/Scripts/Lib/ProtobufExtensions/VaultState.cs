

using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class VaultState
    {
        public string ActiveTitle => Collectibles.FirstOrDefault(x => x.Activated && x.CollectibleDefinition.CollectibleType == CollectibleType.Title)?.CollectibleDefinition?.Name;
        
        public VaultState(VaultState other) : this() 
        { 
            EntityId = other.EntityId;
            Collectibles = other.Collectibles.Select(item => new VaultCollectible() { Id = item.Id, Activated = item.Activated, Count = item.Count }).ToList();
        }

        public VaultState Clone()
        {
            return new VaultState(this);
        }

        public static VaultState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.VaultState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out VaultState result)
        {
            result = SpacetimeService.conn.Db.VaultState.EntityId.Find(EntityId);
            return result != null;
        }
    }
}


