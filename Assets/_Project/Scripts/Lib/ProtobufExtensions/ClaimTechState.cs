using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BitCraft.Spacetime
{
    public partial class ClaimTechState
    {
        public static IEnumerable<ClaimTechState> Enumerator => SpacetimeService.conn.Db.ClaimTechState.Iter();

        public static ClaimTechState Get(ulong entityId) => SpacetimeService.conn.Db.ClaimTechState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out ClaimTechState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public bool HasResearched(int id) => Learned.Contains(id);

        public bool IsHomestead
        {
            get
            {
                var hasHomesteadUpgrade = false;
                foreach (var id in Learned)
                {
                    if (!ClaimTechDesc.TryGet(id, out var desc)) continue;

                    // Migrated townships can have learned both branches.
                    if (desc.IsTownshipUpgrade()) return false;
                    hasHomesteadUpgrade |= desc.IsHomesteadUpgrade();
                }

                return hasHomesteadUpgrade;
            }
        }

        public bool CanResearch(int id)
        {
            if (HasResearched(id) || !ClaimTechDesc.TryGet(id, out var desc) || desc.Tier > (desc.IsTierUpgrade() ? Tier + 1 : Tier)) return false;

            foreach (var requirementId in desc.Requirements)
            {
                if (!HasResearched(requirementId)) return false;
            }

            return true;
        }

        public int MaxSupplies => Learned.Max((System.Func<int, int>)(id => (int)ClaimTechDesc.Get((int)id).Supplies));
        public int MaxMembers => Learned.Max((System.Func<int, int>)(id => (int)ClaimTechDesc.Get((int)id).Members));
        public int MaxTiles => Learned.Max((System.Func<int, int>)(id => (int)ClaimTechDesc.Get((int)id).Area));
        public int Tier => Learned.Max((System.Func<int, int>)(id => (int)ClaimTechDesc.Get((int)id).Tier));

        public float DestroyMultiplier => Learned
            .Select(ClaimTechDesc.Get)
            .Where(desc => desc != null && !float.IsNaN(desc.DestroyMultiplier) && !float.IsInfinity(desc.DestroyMultiplier))
            .Select(desc => desc.DestroyMultiplier)
            .Append(1f)
            .Max();

        // Player claims display their settlement development separately from research eligibility.
        public int DisplayTier
        {
            get
            {
                if (ClaimState.Get(EntityId)?.Neutral == true) return Tier;

                var tier = 1;
                foreach (var id in Learned)
                {
                    var desc = ClaimTechDesc.Get(id);
                    if (desc.TechType is ClaimTechType.Homestead or ClaimTechType.Settlement or ClaimTechType.StarterTech)
                    {
                        tier = Mathf.Max(tier, desc.Tier);
                    }
                }
                return tier;
            }
        }

        public bool EmpireCompatible => Learned.Any(id => id == 10000);
    }
}