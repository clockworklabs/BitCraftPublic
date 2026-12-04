using System.Collections.Generic;
using System.Linq;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.Onboarding.New
{
    public class QuestChainRegistry : ScriptableObject
    {
        [SerializeField, ListDrawerSettings(ListElementLabelName = "QuestChainNameInternal")]
        private List<QuestChain> questChains;

        public Dictionary<int, QuestChain> QuestChains;
        public List<(string name, char icon)> QuestGroups;

        public void Init()
        {
            QuestChains = questChains.ToDictionary(q => q.id);

            QuestGroups = questChains.Select(qc => qc.questGroup.obj)
                .Where(group => group != null)
                .Distinct()
                .OrderBy(group => group.groupName)
                .Select(group => (group.groupName, group.icon))
                .ToList();
        }

        public void RefreshRegistryEditor()
        {
#if UNITY_EDITOR
            StaticDataCache<QuestChain>.Refresh();
            questChains = StaticDataCache<QuestChain>.Get().ToList();
#endif
        }
    }
}