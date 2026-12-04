using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;
using Random = UnityEngine.Random;

#if UNITY_EDITOR
using UnityEditor;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.StaticData
{
    public class QuestStage : StaticDataScriptableObject<QuestStageDesc>
    {
        public enum Type
        {
            ActionSequence,
            Quest,
        }

        [Required, StaticDataFilterable]
        public QuestChain chain;

        public string stageNameInternal;

        public Type type;

        public List<QuestStageCompletionCondition> completionConditions;

        [ShowIf(nameof(type), Type.Quest), InfoBox("This is what gets shown in the tasks lists of the chain in the quest log, with a checkbox next to it so that the player can see progress. Keep it very short like 'Collect Berries'")]
        [Required]
        public string questShortDescription;

        [ShowIf(nameof(type), Type.ActionSequence), InlineEditor]
        [HorizontalGroup("AS")]
        public ActionSequence actionSequence;

        [ShowIf(nameof(type), Type.Quest), InlineEditor]
        [HorizontalGroup("Quest")]
        public Quest quest;

        public override string DisplayName => $"[{chain.DisplayName}] {stageNameInternal}";

        protected override QuestStageDesc ToSats()
        {
            if (type == Type.ActionSequence && actionSequence == null)
            {
#if UNITY_EDITOR
                EditorUtility.DisplayDialog("Static Data Upload", $"QuestStage {DisplayName} has no action sequence assigned!", "Ok");
#endif
                throw new Exception($"QuestStage {DisplayName} has no action sequence assigned!");
            }
            if (type == Type.Quest && quest == null)
            {
#if UNITY_EDITOR
                EditorUtility.DisplayDialog("Static Data Upload", $"QuestStage {DisplayName} has no quest assigned!", "Ok");
#endif
                throw new Exception($"QuestStage {DisplayName} has no quest assigned!");
            }

            return new QuestStageDesc
            {
                Id = id,
                ChainDescId = chain.id,
                Name = stageNameInternal,
                CompletionConditions = completionConditions?.Select(c => c.ToSats())
                                           .ToList() ??
                                       new List<CompletionCondition>()
            };
        }

        public override object GetPrimaryKey(QuestStageDesc sat)
        {
            return sat.Id;
        }

        public override Action<List<QuestStageDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportQuestStageDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_quest_stage_desc";
        }

#if UNITY_EDITOR && ODIN_INSPECTOR
        [ShowIf(nameof(QuestFieldEmpty)), Button(icon: SdfIconType.Plus, name: ""), HorizontalGroup("Quest", width:20)]
        private void CreateNewQuest()
        {
            var window = EditorWindow.GetWindow<QuestStageCreator>();
            window.Initialize(CreateInstance<Quest>(), SaveStage);
            window.Show();
        }
        
        [ShowIf(nameof(ActionSequenceFieldEmpty)), Button(icon: SdfIconType.Plus, name: ""), HorizontalGroup("AS", width:20)]
        private void CreateNewActionSequence()
        {
            var window = EditorWindow.GetWindow<QuestStageCreator>();
            window.Initialize(CreateInstance<ActionSequence>(), SaveStage);
            window.Show();
        }

        private void SaveStage(ScriptableObject stage)
        {
            switch (stage)
            {
                case Quest q: quest = q; break;
                case ActionSequence seq: actionSequence = seq; break;
            }

            EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssets();
        }

        private bool QuestFieldEmpty()
        {
            return quest == null & type == Type.Quest;
        }
        
        private bool ActionSequenceFieldEmpty()
        {
            return actionSequence == null & type == Type.ActionSequence;
        }
#endif
    }

#if UNITY_EDITOR && ODIN_INSPECTOR
    public class QuestStageCreator: OdinEditorWindow
    {
        [OnValueChanged(nameof(CopyTemplate)), LabelText("Template"), ShowIf(nameof(IsQuestTemplate))]
        public Quest questTemplate;
        
        [OnValueChanged(nameof(CopyTemplate)), LabelText("Template"), ShowIf(nameof(IsActionSequenceTemplate))]
        public ActionSequence asTemplate;
        
        [InlineEditor(ObjectFieldMode = InlineEditorObjectFieldModes.Hidden)]
        public ScriptableObject newObject;
        
        private Action<ScriptableObject> _onSaved;

        public void Initialize(ScriptableObject blankTemplate, Action<ScriptableObject> onSaved)
        {
            _onSaved = onSaved;
            newObject = blankTemplate;
        }

        [Button("Save", Stretch = false, Icon = SdfIconType.Save, ButtonAlignment = 0, ButtonHeight = 30)]
        private void CreateSO()
        {
            var savePath = EditorUtility.SaveFilePanel("Save", QuestChainManager.QuestChainStagePathEditor, "New Object", "asset");
            if (string.IsNullOrEmpty(savePath))
                return;

            int index = savePath.IndexOf("Assets/");
            savePath = savePath.Substring(index);
            
            AssetDatabase.CreateAsset(newObject, savePath);
            AssetDatabase.SaveAssets();
            
            _onSaved?.Invoke(newObject);

            CopyTemplate();
            Close();
        }

        private void CopyTemplate()
        {
            if (questTemplate != null)
            {
                newObject = Instantiate(questTemplate);
            }
            if (asTemplate != null)
            {
                newObject = Instantiate(asTemplate);
            }
        }
        
        private bool IsQuestTemplate => newObject != null && newObject.GetType() == typeof(Quest);
        private bool IsActionSequenceTemplate => newObject != null && newObject.GetType() == typeof(ActionSequence);
    }
#endif
}