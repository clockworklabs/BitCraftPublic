using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    [TypeInfoBox("Any PlayerActionType without an entry is considered a BaseLayer action.")]
    public class PlayerAction : StaticDataScriptableObject<PlayerActionDesc>
    {
        public PlayerActionType type;

        public PlayerActionLayer layer;

        [InfoBox("The player may take this action when the base layer is doing one of these actions. If the base " +
                 "layer is doing anything else (other than None) then this action will be denied.")]
        [ShowIf("layer", PlayerActionLayer.UpperBody)]
        [ValueDropdown("GetBaseActions", IsUniqueList = true)]
        public List<PlayerActionType> allowableConcurrentBaseActions;

        public override string DisplayName => type.ToString();
        protected override bool ShowIdInInspector => false;

        protected override PlayerActionDesc ToSats()
        {
            return new PlayerActionDesc
            {
                ActionTypeId = (int)type,
                Layer = layer,
                AllowedConcurrentActionIds = allowableConcurrentBaseActions?.Select(t => (int)t).ToList()
                    ?? new List<int>()
            };
        }

        public override Action<List<PlayerActionDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportPlayerActionDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_player_action_desc";
        }

#if UNITY_EDITOR
        private IEnumerable<ValueDropdownItem> GetBaseActions()
        {
            StaticDataCache<PlayerAction>.Refresh();
            var nonBaseActions = StaticDataCache<PlayerAction>.Get()
                .Where(a => a.layer != PlayerActionLayer.Base)
                .Select(a => a.type);

            return Enum.GetValues(typeof(PlayerActionType))
                .Cast<PlayerActionType>()
                .Where(a => a != PlayerActionType.None)
                .Except(nonBaseActions)
                .Select(a => new ValueDropdownItem(a.ToString(), a));
        }
#endif

        public override object GetPrimaryKey(PlayerActionDesc sat)
        {
            return sat.ActionTypeId;
        }

    }
}



