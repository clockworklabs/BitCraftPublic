using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.VFX;

namespace BitCraft.StaticData
{
    public partial class Buff : StaticDataScriptableObject<BuffDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string buffName;

        [IconDropdown]
        public char icon;

        [StaticDataFilterable]
        public BuffType buffType;

        public int priority;

        public int duration;

        public float warnTime;

        public bool onlineTimestamp;

        public bool beneficial;

        [StaticDataFilterable]
        public List<BuffStat> stats;

        public VfxReference vfx;

        public VfxAttachmentPoint vfxAttachmentPoint;

        public override string DisplayName => buffName;

        protected override BuffDesc ToSats()
        {
            if (stats != null && stats.Any(b => b.statType == CharacterStatType.SprintMultiplier || b.statType == CharacterStatType.SprintStaminaDrain))
            {
                UnityEngine.Debug.LogError($"Buff {buffName} ({id}) has SprintMultiplier or SprintStaminaDrain stat");
            }
            return new BuffDesc()
            {
                Id = id,
                BuffTypeId = buffType != null ? buffType.id : 0,
                Description = buffName,
                Priority = priority,
                Duration = duration,
                WarnTime = warnTime,
                OnlineTimestamp = onlineTimestamp,
                Beneficial = beneficial,
                IconAssetName = icon != default ? StaticDataHelper.CharToUnicode(icon) : "",
                Stats = stats?.Select(stat => stat.ToSats()).ToList() ?? new List<CsvStatEntry>(),
                Vfx = vfx.key ?? "",
                VfxAttachmentPoint = vfxAttachmentPoint,
            };
        }

        public override Action<List<BuffDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportBuffDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_buff_desc";
        }

        public override object GetPrimaryKey(BuffDesc sat)
        {
            return sat.Id;
        }

    }
}