using System.Collections.Generic;
using System.Linq;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.VFX.Emitters
{
    public class PassiveCraftVisualRuleset : ScriptableObject
    {
        [InfoBox("Only show recipe IDs below for this building type (When 'A specific recipe' is chosen).")]
        public BuildingType buildingTypeFilter;

        [SerializeField, ListDrawerSettings(ListElementLabelName = "RuleName")]
        public List<PassiveCraftVisualRule> rules;
    }
}