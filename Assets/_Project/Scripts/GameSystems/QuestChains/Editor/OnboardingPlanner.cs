#if ODIN_INSPECTOR
using System;
using System.IO;
using System.Linq;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities;
using Sirenix.Utilities.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Serialization;
using Object = UnityEngine.Object;

namespace BitCraft.Onboarding.New
{
    public class OnboardingPlanner : OdinMenuEditorWindow
    {
        private ActionSequence _selectedState;
        private Quest _selectedQuest;
        private QuestChainRegistry _registry;

        [MenuItem("BitCraft/Onboarding Planner %E")]
        private static void ShowWindow()
        {
            GetWindow(typeof(OnboardingPlanner), false, "Onboarding Planner");
        }

        public void RebuildTree()
        {
            ForceMenuTreeRebuild();
        }

        private void OnInspectorUpdate()
        {
            // For live-updating debug views.
            Repaint();
        }

        protected override void OnImGUI()
        {
            SirenixEditorGUI.Title("Onboarding Planner", "Manage player onboarding in one friendly editor!", TextAlignment.Center, true);
            EditorGUILayout.Space();

            base.OnImGUI();
        }

        protected override OdinMenuTree BuildMenuTree()
        {
            _registry = AssetDatabaseExtensions.DeepFindAssetOfType<QuestChainRegistry>(QuestChainManager.QuestChainStagePathEditor);
            //_questList = AssetDatabaseExtensions.DeepFindAssetOfType<OnboardingQuestList>(OnboardingQuestsSOPath);

            var tree = new OdinMenuTree(false)
            {
                {"Debugging", new OnboardingDebugger(), SdfIconType.Bug},
                {"Active State List", _registry, SdfIconType.List},
                //{"Active Quest List", _questList, SdfIconType.List},
                {"States", null, SdfIconType.Collection},
                {"Quests", null, SdfIconType.Check2Square}
            };

            //tree.Add("States/New State", new OnboardingSOCreator<ActionSequence>(this), SdfIconType.Plus);
            var allStates = AssetDatabaseExtensions.DeepFindAllAssetsOfType<ActionSequence>(QuestChainManager.QuestChainStagePathEditor).ToList();
            if (allStates != null && allStates.Count > 0)
            {
                var stateMenuItems = allStates.Select(state => new ScriptableObjectMenuItem<ActionSequence>(state, this))
                    .OrderBy(item => item.SO.Order);
                foreach (var item in stateMenuItems)
                {
                    //var isAddedToList = _registry.FindStateWithId(item.SO.Id, null) != null;
                    tree.Add($"States/{item.SO.Collection}/{item.SO.name}", item, SdfIconType.Circle);
                }
            }

            //tree.Add("Quests/New Quest", new OnboardingSOCreator<Quest>(this), SdfIconType.Plus);
            var allQuests = AssetDatabaseExtensions.DeepFindAllAssetsOfType<Quest>(QuestChainManager.QuestChainStagePathEditor).ToList();
            if (allQuests != null && allQuests.Count > 0)
            {
                var questMenuItems = allQuests.Select(q => new ScriptableObjectMenuItem<Quest>(q, this))
                    .OrderBy(item => item.SO.Order)
                    .ThenBy(item => item.SO.name);
                foreach (var item in questMenuItems)
                {
                    //var isAddedToList = _questList.quests.Contains(item.SO);
                    tree.Add($"Quests/{item.SO.Collection}/{item.SO.name}", item, SdfIconType.Circle);
                }
            }

            tree.Selection.SelectionConfirmed -= OnDoubleClickItem;
            tree.Selection.SelectionConfirmed += OnDoubleClickItem;

            return tree;
        }

        private void OnDoubleClickItem(OdinMenuTreeSelection selected)
        {
            if (selected.SelectedValue is SOMenuItemBase item)
            {
                EditorGUIUtility.PingObject(item.Obj);
            }
        }

        private class SOMenuItemBase
        {
            public ScriptableObject Obj { get; protected set; }
        }

        private class ScriptableObjectMenuItem<T> : SOMenuItemBase where T : ScriptableObject
        {
            [InlineEditor(ObjectFieldMode = InlineEditorObjectFieldModes.Hidden)]
            public T SO;

            private OnboardingPlanner _planner;

            public ScriptableObjectMenuItem(T so, OnboardingPlanner planner)
            {
                Obj = so;
                SO = so;
                _planner = planner;
            }

            [Button(Icon = SdfIconType.Pencil, ButtonAlignment = 0, ButtonHeight = 30)]
            [PropertyOrder(-10), VerticalGroup("Main", PaddingBottom = 8), HorizontalGroup("Main/Buttons", width: 100)]
            public void Rename()
            {
                var input = new StringPopup(SO.name);
                var window = InspectObjectInDropDown(input);
                input.Callback = (newName) =>
                {
                    window.Close();
                    var path = AssetDatabase.GetAssetPath(SO);
                    AssetDatabase.RenameAsset(path, newName);
                };
            }

            [Button(Icon = SdfIconType.Trash, ButtonAlignment = 0, ButtonHeight = 30), HorizontalGroup("Main/Buttons", width: 100)]
            public void Delete()
            {
                var confirm = EditorUtility.DisplayDialog("Delete", "Are you sure you want to delete this object?", "OK", "Cancel");
                if (!confirm)
                    return;

                // if (SO is ActionSequence state)
                // {
                //     _planner.RemoveStateFromList(state);
                // }
                // if (SO is Quest quest)
                // {
                //     _planner.RemoveQuestFromList(quest);
                // }

                var path = AssetDatabase.GetAssetPath(SO);
                AssetDatabase.DeleteAsset(path);
            }

            // [Button(Icon = SdfIconType.Files, ButtonAlignment = 0, ButtonHeight = 30), HorizontalGroup("Main/Buttons", width: 100)]
            // public void Duplicate()
            // {
            //     ScriptableObject copySO = null;
            //     if (SO is ActionSequence state)
            //     {
            //         var copy = Instantiate(state);
            //         copy.name = state.name + "Copy";
            //         copy.GenerateNewId();
            //         copy.Order += 0.01f;
            //         copySO = copy;
            //     }
            //
            //     if (SO is Quest quest)
            //     {
            //         var copy = Instantiate(quest);
            //         copy.name = quest.name + "Copy";
            //         copy.GenerateNewId();
            //         copy.Order += 0.01f;
            //         copySO = copy;
            //     }
            //
            //     if (copySO == null)
            //     {
            //         return;
            //     }
            //
            //     var directory = Path.GetDirectoryName(AssetDatabase.GetAssetPath(SO));
            //     var assetPath = Path.Combine(directory, copySO.name);
            //     assetPath = AssetDatabase.GenerateUniqueAssetPath(assetPath + ".asset");
            //     AssetDatabase.CreateAsset(copySO, assetPath);
            //
            //     // Previously I was adding the generated in-memory scriptable object to the list, which I thought was 
            //     // the cause of null entries in the quest/state lists every time unity restarts, so I test this by 
            //     // again adding an in-memory copy and restarting unity, and guess what? It worked fine. So now I have 
            //     // no clue what's causing these damn null entries, but I'm adding the actual asset here anyway just in case.
            //     // Sometimes scriptable objects can be so dumb.
            //     switch (AssetDatabase.LoadAssetAtPath<ScriptableObject>(assetPath))
            //     {
            //         case ActionSequence s:
            //             _planner.AddStateToList(s);
            //             break;
            //         case Quest q:
            //             _planner.AddQuestToList(q);
            //             break;
            //     }
            //
            //     _planner.RebuildTree();
            // }

            [Serializable]
            private class StringPopup
            {
                public string NewName;
                public Action<string> Callback;

                public StringPopup(string oldName)
                {
                    NewName = oldName;
                }

                [Button]
                public void Rename()
                {
                    Callback?.Invoke(NewName);
                }
            }
        }
    }
}
#endif