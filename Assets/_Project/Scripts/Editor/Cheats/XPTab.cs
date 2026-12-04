using System.Collections;
using System.Collections.Generic;
using Unity.EditorCoroutines.Editor;
using UnityEditor;
using UnityEngine;
using BitCraft.Spacetime;
using System.Linq;

namespace BitCraft.Cheats
{
    public class XPTab : CheatTab
    {
        private List<SkillDesc> Skills = new List<SkillDesc>();

        private Vector2 ScrollPosition;

        private int XP = 1;
        private int GenericId = 1;

        public override void OnPlayMode(bool playMode)
        {
            if (playMode)
            {
                EditorCoroutineUtility.StartCoroutine(SetSkills(), this);
            }
            else
            {
                Skills.Clear();
            }
        }

        private IEnumerator SetSkills()
        {
            while (SpacetimeService.conn == null || SkillDesc.Enumerator.Count() == 0)
            {
                yield return new EditorWaitForSeconds(1f);
            }

            Skills.AddRange(SkillDesc.Enumerator.Where(s => s.Name != "ANY"));
        }

        protected override void RenderHeader()
        {
            XP = EditorGUILayout.IntField("XP", XP);
        }

        protected override void RenderCheatArea(ulong playerId, bool isInteractable)
        {
            ScrollPosition = EditorGUILayout.BeginScrollView(ScrollPosition);

            AddGeneric(playerId);

            for (int i = 0, n = Skills.Count; i < n; i++)
            {
                var skill = Skills[i];

                AddSkill(skill, playerId, i % 2 == 0);
            }

            EditorGUILayout.EndScrollView();
        }

        private void AddGeneric(ulong playerId)
        {
            EditorGUILayout.BeginHorizontal(OddStyle);

            GenericId = EditorGUILayout.IntField(GUIContent.none, GenericId);
            if (GUILayout.Button("Cheat"))
            {
                Cheat(playerId, GenericId);
            }

            EditorGUILayout.EndHorizontal();
        }

        private void AddSkill(SkillDesc skill, ulong playerId, bool even)
        {
            EditorGUILayout.BeginHorizontal(even ? EvenStyle : OddStyle);

            EditorGUILayout.LabelField($"{skill.Id}: {skill.Name}");
            if (GUILayout.Button("Cheat"))
            {
                Cheat(playerId, skill.Id);
            }

            EditorGUILayout.EndHorizontal();
        }

        private void Cheat(ulong playerId, int skillId)
        {
            CheatCommands.GrantExperience(playerId, skillId, XP );
        }
    }
}
