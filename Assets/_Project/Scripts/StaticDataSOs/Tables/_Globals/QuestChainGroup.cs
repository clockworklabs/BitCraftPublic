using System;
using System.Collections.Generic;
using System.Text;
using Sirenix.OdinInspector;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BitCraft.StaticData
{
    public class QuestChainGroup : ScriptableObject
    {
        public string groupName;
        [IconDropdown]
        public char icon;

        public override string ToString()
        {
            return groupName;
        }

#if UNITY_EDITOR
        [Button]
        private void GetReferences()
        {
            var sb = new StringBuilder($"References for {groupName}:\n");
            sb.AppendLine("====================");
            sb.AppendLine();
            foreach (var chain in StaticDataCache<QuestChain>.Get())
            {
                if (chain.questGroup?.obj == this)
                {
                    sb.AppendLine(chain.DisplayName);
                }
            }
            EditorUtility.DisplayDialog("References", sb.ToString(), "OK");
        }
#endif
    }
}