using BitCraft.GameSystems.AssetManagement;
using BitCraft.Tools;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BitCraft.Spacetime
{
    public partial class PillarShapingDesc
    {
        private static Dictionary<int, HexTileTemplate> hexTileTemplates = new Dictionary<int, HexTileTemplate>();
        public static HexTileTemplate GetHexTileTemplate(int id) => hexTileTemplates[id];

        public static IEnumerable<PillarShapingDesc> Enumerator => SpacetimeService.conn.Db.PillarShapingDesc.Iter();

        public static PillarShapingDesc Get(int id) => SpacetimeService.conn.Db.PillarShapingDesc.Id.Find(id);
        public static bool TryGet(int id, out PillarShapingDesc value)
        {
            value = Get(id);
            return value != null;
        }

        [RuntimeInitializeOnLoadMethod]
        private static void RuntimeInitializeOnLoad()
        {
            GameInitializer.OnSubscriptionsLoaded += Init;
        }

        private static void Init()
        {
            GameInitializer.OnSubscriptionsLoaded -= Init;
            foreach (var desc in Enumerator)
            {
                AddressableAssetsManager.LoadFromGuid<HexTileTemplate>(desc.PrefabAddress, so =>
                {
                    if (so != null)
                    {
                        hexTileTemplates[desc.Id] = so;
                    }
                });
            }
        }



    }
}