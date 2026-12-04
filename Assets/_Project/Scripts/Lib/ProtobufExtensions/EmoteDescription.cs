using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BitCraft.Spacetime
{
    public partial class EmoteDesc
    {
        public static IEnumerable<EmoteDesc> Enumerator => SpacetimeService.conn.Db.EmoteDesc.Iter();

        public static EmoteDesc Get(int id) => SpacetimeService.conn.Db.EmoteDesc.Id.Find(id);
        public static bool TryGet(int id, out EmoteDesc result)
        {
            result = Get(id);
            return result != null;
        }

        public static EmoteDesc GetFromCollectible(int collectibleId) => SpacetimeService.conn.Db.EmoteDesc.EnabledByCollectibleId.Filter(collectibleId).FirstOrDefault();
        public static bool TryGetFromCollectible(int collectibleId, out EmoteDesc result)
        {
            result = GetFromCollectible(collectibleId);
            return result != null;
        }

        public static EmoteDesc GetByKeyCode(KeyCode code)
        {
            return Enumerator.FirstOrDefault(e =>
            {
                if (Enum.TryParse<KeyCode>(e.KeyCode, true, out var keyCode))
                {
                    return keyCode == code;
                }
                return false;
            });
        }

    }
}