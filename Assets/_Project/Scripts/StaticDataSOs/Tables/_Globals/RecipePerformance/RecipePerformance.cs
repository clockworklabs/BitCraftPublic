using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Audio;
using BitCraft.GameSystems.AssetManagement;
using Sirenix.OdinInspector;
using UnityEngine;
using Random = UnityEngine.Random;

#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.StaticData
{
    public class RecipePerformance : ScriptableObject
    {
        [ReadOnly]
        public int id;

        [InlineButton("PreviewAnimation", SdfIconType.Play, "")]
        public AnimationSet animationSet;

        public GlobalPicker<ToolMeshType> toolMeshType;

        public GlobalPicker<AudioMaterial> material;

        [VerticalGroup("AssetOnly", VisibleIf = "IsAsset")]
        [InlineButton("Editor_CreateAudioMap", SdfIconType.Speaker, "Create Audio", ShowIf = "@this.audioMap == null")]
        [InlineEditor(InlineEditorObjectFieldModes.Hidden), BoxGroup("AssetOnly/Audio")]
        public RecipePerformanceAudioMap audioMap;

        private static Dictionary<int, RecipePerformance> _lookup;
        private static RecipePerformance _defaultPerformance;

        public static bool TryGet(int id, out RecipePerformance performance)
        {
            performance = null;
            if (_lookup == null)
            {
                return false;
            }
            return _lookup.TryGetValue(id, out performance);
        }
        public static RecipePerformance GetWithDefault(int id) => TryGet(id, out var performance) ? performance : _defaultPerformance;

        public static void LoadAssets(Action done)
        {
            AddressableAssetsManager.LoadScriptableObject<RecipePerformanceList>("StaticDataGlobals/RecipePerformanceList",
                (performances) =>
                {
                    _lookup = performances.recipePerformances.Where(p => p != null)
                        .ToDictionary(p => p.id);
                    _defaultPerformance = _lookup[1];
                    done();
                });
        }

        public string DetermineFileName()
        {
            var setName = animationSet != null ? animationSet.name : "NullAnim";
            var toolType = toolMeshType.obj != null ? toolMeshType.obj.meshTypeName : "NullTool";
            var audioMat = material.obj != null ? material.obj.materialName : "NullAudioMat";

            return $"Perf_{setName}_{toolType}_{audioMat}";
        }

        public string DetermineFriendlyName()
        {
            return name.Replace("Perf_", "").Replace("_", " ");
        }

#if UNITY_EDITOR
        public void Editor_GenerateIdIfBad()
        {
            StaticDataHelper.RefreshGlobals<RecipePerformance>();
            var existingIds = StaticDataHelper.LoadGlobals<RecipePerformance>()
                .Where(p => p != this)
               .Select(p => p.id).ToList();

            while(id <= 0 || existingIds.Contains(id))
            {
                id = Random.Range(1, 1000);
            }
        }
        
        public AnimationClip Editor_FindClipFromStateName(string stateName)
        {
            if (animationSet == null || string.IsNullOrEmpty(stateName))
            {
                return null;
            }

            var animator = StaticDataHelper.LoadPlayerAnimatorController();
            return FindClipInStateMachine(animator.layers[0].stateMachine, stateName);
        }

        private bool IsAsset()
        {
            return !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(this));
        }
        
        public void Editor_CreateAudioMap()
        {
            var newMap = ScriptableObject.CreateInstance<RecipePerformanceAudioMap>();
            newMap.RecipePerformance = this;
            audioMap = newMap;

            var thisPath = AssetDatabase.GetAssetPath(this);
            var fileName = Path.GetFileNameWithoutExtension(thisPath) + "_Audio";
            var savePath = $"{Path.GetDirectoryName(thisPath)}/{fileName}.asset";
            
            EditorUtility.SetDirty(this);
            AssetDatabase.CreateAsset(newMap, savePath);
        }
        
#if ODIN_INSPECTOR
        private void PreviewAnimation()
        {
            var clip = Editor_FindClipFromStateName(animationSet.LoopAnimation);
            if (clip == null)
            {
                return;
            }

            string fbxPath = AssetDatabase.GetAssetPath(clip);
            var fbxAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(fbxPath);
            StaticDataHelper.OpenInspectorWindowNearCursor(fbxAsset);
        }
#endif  // ODIN_INSPECTOR (PreviewAnimation is only reachable from an Odin inline button)

        private AnimationClip FindClipInStateMachine(AnimatorStateMachine stateMachine, string stateName)
        {
            var state = stateMachine.states.FirstOrDefault(s =>
                s.state.name.Equals(stateName, StringComparison.OrdinalIgnoreCase)
                && s.state.motion is AnimationClip);

            if (state.state != null)
            {
                return state.state.motion as AnimationClip;
            }

            foreach (var childStateMachine in stateMachine.stateMachines)
            {
                var clip = FindClipInStateMachine(childStateMachine.stateMachine, stateName);
                if (clip != null)
                {
                    return clip;
                }
            }

            return null;
        }

#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
        [VerticalGroup("AssetOnly"), Button(Icon = SdfIconType.Search, ButtonHeight = 30)]
        private void FindReferences()
        {
            RecipePerformanceReferenceWindow.Open(this);
        }

        private class RecipePerformanceReferenceWindow : OdinEditorWindow
        {
            [InlineButton("SelectCraft", SdfIconType.Cursor, "")]
            public List<Crafting> craftingRecipes;

            [InlineButton("SelectConstr", SdfIconType.Cursor, "")]
            public List<ConstructionRecipe> constructionRecipes;

            [InlineButton("SelectDeconstr", SdfIconType.Cursor, "")]
            public List<Deconstruction> deconstructionRecipes;

            [InlineButton("SelectExtr", SdfIconType.Cursor, "")]
            public List<Extraction> extractionRecipes;

            [InlineButton("SelectPlacements", SdfIconType.Cursor, "")]
            public List<ResourcePlacement> resourcePlacementRecipes;

            [InlineButton("SelectTerraforms", SdfIconType.Cursor, "")]
            public List<Terraform> terraforms;

            [InlineButton("SelectConversions", SdfIconType.Cursor, "")]
            public List<ItemConversionRecipe> itemConversionRcipes;

            public static void Open(RecipePerformance p)
            {
                var w = GetWindow<RecipePerformanceReferenceWindow>();

                StaticDataCache<Crafting>.Refresh();
                w.craftingRecipes = StaticDataCache<Crafting>.Get()
                    .Where(c => c.recipePerformance.obj != null && c.recipePerformance.obj == p).ToList();

                StaticDataCache<ConstructionRecipe>.Refresh();
                w.constructionRecipes = StaticDataCache<ConstructionRecipe>.Get()
                    .Where(c => c.recipePerformance.obj != null && c.recipePerformance.obj == p).ToList();

                StaticDataCache<Deconstruction>.Refresh();
                w.deconstructionRecipes = StaticDataCache<Deconstruction>.Get()
                    .Where(c => c.recipePerformance.obj != null && c.recipePerformance.obj == p).ToList();

                StaticDataCache<Extraction>.Refresh();
                w.extractionRecipes = StaticDataCache<Extraction>.Get()
                    .Where(c => c.recipePerformance.obj != null && c.recipePerformance.obj == p).ToList();

                StaticDataCache<ResourcePlacement>.Refresh();
                w.resourcePlacementRecipes = StaticDataCache<ResourcePlacement>.Get()
                    .Where(c => c.recipePerformance.obj != null && c.recipePerformance.obj == p).ToList();

                StaticDataCache<Terraform>.Refresh();
                w.terraforms = StaticDataCache<Terraform>.Get()
                    .Where(c => c.recipePerformance.obj != null && c.recipePerformance.obj == p).ToList();

                StaticDataCache<ItemConversionRecipe>.Refresh();
                w.itemConversionRcipes = StaticDataCache<ItemConversionRecipe>.Get()
                    .Where(c => c.recipePerformance.obj != null && c.recipePerformance.obj == p).ToList();

                w.Show();
            }

            [Button("Close", ButtonSizes.Medium, ButtonHeight = 30)]
            private void ExitButton()
            {
                Close();
            }

            private void SelectCraft()
            {
                Selection.objects = craftingRecipes.ToArray();
            }

            private void SelectConstr()
            {
                Selection.objects = constructionRecipes.ToArray();
            }

            private void SelectDeconstr()
            {
                Selection.objects = deconstructionRecipes.ToArray();
            }

            private void SelectExtr()
            {
                Selection.objects = extractionRecipes.ToArray();
            }

            private void SelectPlacements()
            {
                Selection.objects = resourcePlacementRecipes.ToArray();
            }

            private void SelectTerraforms()
            {
                Selection.objects = terraforms.ToArray();
            }

            private void SelectConversions()
            {
                Selection.objects = itemConversionRcipes.ToArray();
            }
        }
#endif
    }
}