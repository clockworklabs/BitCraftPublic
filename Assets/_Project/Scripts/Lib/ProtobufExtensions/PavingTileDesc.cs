using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BitCraft.Spacetime
{
    public partial class PavingTileDesc
    {
        public static IEnumerable<PavingTileDesc> Enumerator => SpacetimeService.conn.Db.PavingTileDesc.Iter();

        public static PavingTileDesc Get(int id) => SpacetimeService.conn.Db.PavingTileDesc.Id.Find(id);
        public static bool TryGet(int id, out PavingTileDesc value)
        {
            value = Get(id);
            return value != null;
        }

        public bool TryGetStatModifier(CharacterStatType type, out CsvStatEntry val)
        {
            switch (type)
            {
                case CharacterStatType.MovementMultiplier:
                case CharacterStatType.SprintMultiplier:
                case CharacterStatType.SprintStaminaDrain:
                    foreach (var stat in StatEffects)
                    {
                        if (stat.Id == type)
                        {
                            val = stat;
                            return true;
                        }
                    }

                    val = null;
                    return false;

                default:
                    throw new System.Exception($"Pavement cannot provide stat '{type}'");
            }
        }

        public float ApplyStatToValue(float val, CharacterStatType type)
        {
            if (TryGetStatModifier(type, out var stat))
            {
                var desc = CharacterStatDesc.Get(type);
                val = stat.ApplyToValue(val);
                return Mathf.Clamp(val, desc.MinValue, desc.MaxValue);
            }
            return val;
        }
    }
}