#if ODIN_INSPECTOR
using BitCraft.Audio.Params;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities;
using Sirenix.Utilities.Editor;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BitCraft.StaticData;
using Unity.Entities.UniversalDelegates;
using UnityEditor;
using UnityEngine;

namespace BitCraft.Audio
{
    public class AudioHub : OdinMenuEditorWindow
    {
        [MenuItem("BitCraft/Audio Hub %Q")]
        private static void ShowWindow()
        {
            GetWindow(typeof(AudioHub), false, "Audio Hub");
        }

        public void RebuildMenuTree()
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
            SirenixEditorGUI.Title("Audio Hub", "Manage your audio in one friendly editor!", TextAlignment.Center, true);
            EditorGUILayout.Space();

            base.OnImGUI();
        }

        protected override OdinMenuTree BuildMenuTree()
        {
            var audioBedSO = AssetDatabaseExtensions.DeepFindAssetOfType<AudioBedSettings>(Audio.AudioSOPath);
            var globalParamsSO = AssetDatabaseExtensions.DeepFindAssetOfType<GlobalParamProviders>(Audio.AudioSOPath);

            var tree = new OdinMenuTree(true)
            {
                { "Audio Bed", audioBedSO, SdfIconType.Soundwave },
                { "Global Parameters", globalParamsSO, SdfIconType.Diagram2 },
                { "Animations SFX", null, SdfIconType.Play },
                { "Prefab Loops", new PointSourceEntityCreator(this), SdfIconType.ArrowRepeat},
                { "Events", null, SdfIconType.BrightnessAltHigh},
                { "UI", null, SdfIconType.Mouse2},
            };

            tree.AddAllAssetsAtPath("Animations SFX", Audio.AudioSOPath, typeof(AnimationSFX), true, true);

            AddAllPointSourceAudiosToTree(tree);
            AddEventsToTree(tree);
            AddUIAssetsToTree(tree);
            AddSettingsToTree(tree);
            AddDebugViewsToTree(tree);

            tree.Selection.SelectionConfirmed -= OnDoubleClickItem;
            tree.Selection.SelectionConfirmed += OnDoubleClickItem;

            return tree;
        }

        private void OnDoubleClickItem(OdinMenuTreeSelection selected)
        {
            ScriptableObject obj = selected.SelectedValue as ScriptableObject;
            if (obj)
                EditorGUIUtility.PingObject(obj);

            PointSourceMenuItem ps = selected.SelectedValue as PointSourceMenuItem;
            if (ps != null)
                ps.OpenPrefab();

            if (selected.First().GetFullPath() == "Prefab Loops/Entities")
                EditorGUIUtility.PingObject(PointSourceEntities.LoadFromAssetDatabase());

            AHDebugView debugView = selected.SelectedValue as AHDebugView;
            if (debugView != null)
                debugView.OnDoubleClick();
        }

        private void AddAllPointSourceAudiosToTree(OdinMenuTree tree)
        {
            var pointSourceList = PointSourceEntities.LoadFromAssetDatabase();
            var entityMenuItems = pointSourceList.Entities.Select(entity => new PointSourceMenuItem(entity, this)).OrderBy(menuItem => menuItem.Entity.name);

            tree.AddRange(entityMenuItems, (menuItem) =>
            {
                if (!menuItem.PointSourceEntity)
                    return $"Prefab Loops/Entities/_ERROR/{menuItem.Entity.name}";
                return $"Prefab Loops/Entities/{menuItem.PointSourceEntity.Group ?? ""}/{menuItem.Entity.name}";
            });

            var prefabs = AssetDatabase.GetAllAssetPaths()
                .Where(x => x.StartsWith(PointSourceAudio.PrefabPath))
                .Select(x =>
                {
                    var go = AssetDatabase.LoadAssetAtPath<GameObject>(x);
                    if (go == null) // True in the case of a folder.
                    {
                        return null;
                    }
                    return new PointSourceMenuItem(AssetDatabase.LoadAssetAtPath<GameObject>(x), this);
                }).Where(x => x != null);

            tree.AddRange(prefabs, menuItem => $"Prefab Loops/Prefabs/{menuItem.Entity.name}");
        }

        private void AddEventsToTree(OdinMenuTree tree)
        {
            var deathAudio = AssetDatabaseExtensions.DeepFindAssetOfType<DeathAudioMap>(Audio.AudioSOPath);
            tree.Add("Events/Death Audio", deathAudio);

            var craftAudio = AssetDatabaseExtensions.DeepFindAssetOfType<CraftAudioMap>(Audio.AudioSOPath);
            tree.Add("Events/Craft Audio", craftAudio);

            var playerActionAudio = AssetDatabaseExtensions.DeepFindAssetOfType<PlayerActionsAudioMap>(Audio.AudioSOPath);
            tree.Add("Events/Player Actions", playerActionAudio);

            var depleteAudio = AssetDatabaseExtensions.DeepFindAssetOfType<ExtractDepletionAudioMap>(Audio.AudioSOPath);
            tree.Add("Events/Extract Depletion", new SOWithDebugger<AHDV_ExtractDepeletion>(depleteAudio));

            var collapseAudio = AssetDatabaseExtensions.DeepFindAssetOfType<RuinsCollapseAudioMap>(Audio.AudioSOPath);
            tree.Add("Events/Ruins Collapse", collapseAudio);

            var interiorTransition = AssetDatabaseExtensions.DeepFindAssetOfType<InteriorTransitionAudioMap>(Audio.AudioSOPath);
            tree.Add("Events/Interior Transitions", interiorTransition);

            var treeFelling = AssetDatabaseExtensions.DeepFindAssetOfType<TreeFellingAudioMap>(Audio.AudioSOPath);
            tree.Add("Events/Tree Felling", treeFelling);

            var wispEvents = AssetDatabaseExtensions.DeepFindAssetOfType<WispEventsAudioMap>(Audio.AudioSOPath);
            tree.Add("Events/Wisp Events", wispEvents);

            var levelupEvents = AssetDatabaseExtensions.DeepFindAssetOfType<LevelupAudioMap>(Audio.AudioSOPath);
            tree.Add("Events/Levelup", levelupEvents);

            var siegeEvents = AssetDatabaseExtensions.DeepFindAssetOfType<SiegeEventsAudioMap>(Audio.AudioSOPath);
            tree.Add("Events/Sieges", siegeEvents);

            var combat = AssetDatabaseExtensions.DeepFindAssetOfType<CombatActionAudioMap>(Audio.AudioSOPath);
            tree.Add("Events/Combat", combat);

            var terraform = AssetDatabaseExtensions.DeepFindAssetOfType<TerraformAudioMap>(Audio.AudioSOPath);
            tree.Add("Events/Terraforming", terraform);

            var recipePerformances = StaticDataHelper.LoadGlobals<RecipePerformance>();
            tree.AddRange(recipePerformances, (p) => $"Events/Recipe Performances/{p.DetermineFriendlyName()}");
        }

        private void AddUIAssetsToTree(OdinMenuTree tree)
        {
            var buttonMap = AssetDatabaseExtensions.DeepFindAssetOfType<ButtonAudioMap>(Audio.AudioSOPath);
            tree.Add("UI/Buttons", new SOWithDebugger<AHDV_Buttons>(buttonMap));

            var popupMap = AssetDatabaseExtensions.DeepFindAssetOfType<PopupAudioMap>(Audio.AudioSOPath);
            tree.Add("UI/Popups", new SOWithDebugger<AHDV_Popups>(popupMap));

            var itemGainMap = AssetDatabaseExtensions.DeepFindAssetOfType<ItemGainMap>(Audio.AudioSOPath);
            tree.Add("UI/Item Pickups", new SOWithDebugger<AHDV_ItemPickups>(itemGainMap));

            var inputAudio = AssetDatabaseExtensions.DeepFindAssetOfType<InputFieldAudio>(Audio.AudioSOPath);
            tree.Add("UI/Typing Audio", inputAudio);

            var dragDropMap = AssetDatabaseExtensions.DeepFindAssetOfType<DragDropAudioMap>(Audio.AudioSOPath);
            tree.Add("UI/Drag & Drop", new SOWithDebugger<AHDV_DragDrop>(dragDropMap));

            var equipAudio = AssetDatabaseExtensions.DeepFindAssetOfType<EquipActionAudioMap>(Audio.AudioSOPath);
            tree.Add("UI/Equip Audio", equipAudio);

            var mapAudio = AssetDatabaseExtensions.DeepFindAssetOfType<MapAudioMap>(Audio.AudioSOPath);
            tree.Add("UI/Map Audio", mapAudio);

            var dialogueAudio = AssetDatabaseExtensions.DeepFindAssetOfType<DialogueAudioMap>(Audio.AudioSOPath);
            tree.Add("UI/Dialogue Audio", dialogueAudio);

            var loginScreenAudio = AssetDatabaseExtensions.DeepFindAssetOfType<LoginScreenAudioMap>(Audio.AudioSOPath);
            tree.Add("UI/Login Screen Audio", loginScreenAudio);
        }

        private void AddSettingsToTree(OdinMenuTree tree)
        {
            tree.Add("Settings", null, SdfIconType.Gear);

            var extractMatMap = AssetDatabaseExtensions.DeepFindAssetOfType<ExtractionMaterialMap>(Audio.AudioSOPath);
            tree.Add("Settings/Extraction AudioMats", new SOWithDebugger<AHDV_Extraction>(extractMatMap));

            var pavingMap = AssetDatabaseExtensions.DeepFindAssetOfType<PavingAudioMap>(Audio.AudioSOPath);
            tree.Add("Settings/Paving AudioMats", new SOWithDebugger<AHDV_GroundMaterials>(pavingMap));
        }

        private void AddDebugViewsToTree(OdinMenuTree tree)
        {
            tree.Add("Debug", new DebugHeader(), SdfIconType.Bug);

            var views = typeof(AHDebugView)
            .Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(AHDebugView)) && !t.IsAbstract)
            .Select(t => (AHDebugView)Activator.CreateInstance(t));

            tree.AddRange(views, item => $"Debug/{item.LabelText}");
        }
    }

    [Serializable]
    public class SOWithDebugger<T> where T : AHDebugView, new()
    {
        [FoldoutGroup("Debug"), InlineProperty, HideLabel]
        public T Debugger = new();

        [InlineEditor(objectFieldMode: InlineEditorObjectFieldModes.CompletelyHidden)]
        public ScriptableObject SO;

        public SOWithDebugger(ScriptableObject SO)
        {
            this.SO = SO;
        }
    }
}
#endif