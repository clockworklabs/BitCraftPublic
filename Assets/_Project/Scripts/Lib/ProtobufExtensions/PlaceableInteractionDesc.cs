using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BitCraft.Spacetime
{
    public partial class PlaceableInteractionDesc
    {
        public static IEnumerable<PlaceableInteractionDesc> Enumerator => SpacetimeService.conn.Db.PlaceableInteractionDesc.Iter();

        public static PlaceableInteractionDesc Get(int id) => SpacetimeService.conn.Db.PlaceableInteractionDesc.Id.Find(id);

        public static bool TryGet(int id, out PlaceableInteractionDesc value)
        {
            value = Get(id);
            return value != null;
        }

        public static IEnumerable<PlaceableInteractionDesc> GetByPlaceable(int placeableId) => SpacetimeService.conn.Db.PlaceableInteractionDesc.PlaceableId.Filter(placeableId).OrderBy(x => x.Id);

        public SkillType? GetSkillType()
        {
            var skillId = ExperiencePerProgress.FirstOrDefault()?.SkillId ?? (int)SkillType.None;
            return skillId > (int)SkillType.Any ? (SkillType?)skillId : null;
        }

        public float GetActionDuration(CharacterStatsState stats)
        {
            // Match the server's duration for starting a placeable interaction.
            var skillSpeed = stats.GetSkillSpeed(GetSkillType());
            var gatheringSpeed = stats.GetStat(CharacterStatType.GatheringSpeed);
            return TimeRequirement / Mathf.Max(0.01f, gatheringSpeed + skillSpeed - 1f);
        }
    }
}
