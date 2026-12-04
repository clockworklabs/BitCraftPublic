using BitCraft.Spacetime;
using BitCraft.Audio.Params;
using Sirenix.OdinInspector;
using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.StaticData;
using BitCraft.UI.Randy;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace BitCraft.Audio
{
    [Serializable]
    [TypeInfoBox("This section will show debugging information only while the game is running.")]
    public class DebugHeader { }

    [Serializable]
    public abstract class AHDebugView
    {
        public AHDebugView() { }
        public abstract string LabelText { get; }
        public virtual void OnDoubleClick() { }
    }

    [Serializable]
    public class AHDV_Player : AHDebugView
    {
        [HideLabel, ShowInInspector]
        [InlineEditor(InlineEditorObjectFieldModes.CompletelyHidden)]
        public AnimationAudio Anims => GetPlayerAnims();
        private AnimationAudio anims;

        public override string LabelText => "Player Anims";

        public override void OnDoubleClick()
        {
            Selection.activeGameObject = Anims.gameObject;
            SceneView.lastActiveSceneView.FrameSelected();
        }

        private AnimationAudio GetPlayerAnims()
        {
            if (anims)
                return anims;

            if (!Player.Local)
                return null;

            anims = Player.Local.GetComponentInChildren<AnimationAudio>();
            return anims;
        }
    }

    [Serializable]
    public class AHDV_GlobalParams : AHDebugView
    {
        [HideLabel, ShowInInspector, EnableGUI]
        [InlineEditor(InlineEditorObjectFieldModes.CompletelyHidden)]
        public GlobalParams Globals => GlobalParams.Instance;

        public override string LabelText => "Global Params";

        public override void OnDoubleClick()
        {
            Selection.activeGameObject = Globals.gameObject;
        }
    }

    [Serializable]
    public class AHDV_SurroundingTiles : AHDebugView
    {
        [HideLabel, ShowInInspector]
        [InlineEditor(InlineEditorObjectFieldModes.CompletelyHidden)]
        public SurroundingTileSampler Sampler
        {
            get { return SurroundingTileSampler.Instance; }
            set { SurroundingTileSampler.Instance = value; }
        }

        public override string LabelText => "Surrounding Tiles";

        public override void OnDoubleClick()
        {
            Selection.activeGameObject = Sampler.gameObject;
        }
    }

    [Serializable]
    public class AHDV_Buttons : AHDebugView
    {
        [DisplayAsString, ShowInInspector]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin Display")]
        private string hoveredButton;

        public override string LabelText => "Buttons";

        public AHDV_Buttons() : base()
        {
            AbstractButton.OnHovered -= ButtonHoverDebugging;
            AbstractButton.OnHovered += ButtonHoverDebugging;
        }

        private void ButtonHoverDebugging(ButtonType type, Rect screenSpace)
        {
            hoveredButton = type.ToString();
        }

        [InfoBox("If you've made a change while the game is running, click this and the change will reflect ingame.")]
        [Button("Runtime Update", ButtonHeight = 30, Icon = SdfIconType.Upload)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin Button")]
        private void RebuildDictionary()
        {
            EventAudio.ButtonAudio?.RebuildDictionary();
        }
    }

    [Serializable]
    public class AHDV_Popups : AHDebugView
    {
        [DisplayAsString, ShowInInspector, HorizontalGroup]
        [ListDrawerSettings(IsReadOnly = true, ShowFoldout = false)]
        private List<PopupType> RecentlyOpenedPopups = new();

        [DisplayAsString, ShowInInspector, HorizontalGroup]
        [ListDrawerSettings(IsReadOnly = true, ShowFoldout = false)]
        private List<PopupType> RecentlyClosedPopups = new();

        public override string LabelText => "Popups";

        public AHDV_Popups() : base()
        {
            PopupEvents.OnPopupOpen -= DebugRegisterPopupOpen;
            PopupEvents.OnPopupOpen += DebugRegisterPopupOpen;

            PopupEvents.OnPopupClose -= DebugRegisterPopupClose;
            PopupEvents.OnPopupClose += DebugRegisterPopupClose;
        }

        public void DebugRegisterPopupOpen(PopupType popupType)
        {
            RecentlyOpenedPopups.Insert(0, popupType);
            if (RecentlyOpenedPopups.Count > 5)
                RecentlyOpenedPopups.RemoveAt(5);
        }

        public void DebugRegisterPopupClose(PopupType popupType)
        {
            RecentlyClosedPopups.Insert(0, popupType);
            if (RecentlyClosedPopups.Count > 5)
                RecentlyClosedPopups.RemoveAt(5);
        }

        [InfoBox("If you've made a change while the game is running, click this and the change will reflect ingame.")]
        [Button("Runtime Update", ButtonHeight = 30, Icon = SdfIconType.Upload)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin Button")]
        public void RebuildDictionary()
        {
            EventAudio.PopupAudio?.RebuildDictionary();
        }
    }

    [Serializable]
    public class AHDV_ItemPickups : AHDebugView
    {
        [Serializable]
        private struct RecentlyPickedUpItem
        {
            [TableColumnWidth(200), VerticalGroup("Item"), HideLabel]
            public string NameAndQuantity;
            [TableColumnWidth(100), VerticalGroup("Info")]
            public string Tag;
            [TableColumnWidth(100), VerticalGroup("Info")]
            public string Rarity;
            [VerticalGroup("Event"), HideLabel]
            public string TagEventPlayed;
            [VerticalGroup("Event"), HideLabel]
            public string RarityEventPlayed;
        }

        [TableList(IsReadOnly = true, AlwaysExpanded = true), ShowInInspector]
        private List<RecentlyPickedUpItem> recentlyPickedUpItems = new();

        public override string LabelText => "Item Pickups";

        public AHDV_ItemPickups() : base()
        {
            ItemGainAudio.OnAttemptedToPlayEventForItem -= OnPickupAudio;
            ItemGainAudio.OnAttemptedToPlayEventForItem += OnPickupAudio;
        }

        private void OnPickupAudio(ItemStack stack, AudioReference tagAudio, AudioReference rarityAudio)
        {
            recentlyPickedUpItems.Insert(0, new RecentlyPickedUpItem
            {
                NameAndQuantity = $"{stack.Quantity}x {stack.Item.Name}",
                Tag = stack.Item.Tag,
                Rarity = stack.Item.Rarity.ToString(),
                TagEventPlayed = tagAudio.Event.Path,
                RarityEventPlayed = rarityAudio.Event.Path

            });
            if (recentlyPickedUpItems.Count > 5)
                recentlyPickedUpItems.RemoveAt(recentlyPickedUpItems.Count - 1);
        }

        [InfoBox("If you've made a change while the game is running, click this and the change will reflect ingame.")]
        [Button("Runtime Update", ButtonHeight = 30, Icon = SdfIconType.Upload)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin Button")]
        private void RebuildDictionary()
        {
            EventAudio.ItemGainedAudio?.RebuildDictionaries();
        }
    }

    [Serializable]
    [TypeInfoBox("This displays info about the most recent resource the local player has extracted.")]
    public class AHDV_Extraction : AHDebugView
    {
        [HorizontalGroup("Titles", 40), HideLabel, ReadOnly, DisplayAsString]
        public string idLabel = "ID";

        [HorizontalGroup("Titles", 240), HideLabel, ReadOnly, DisplayAsString]
        public string resLabel = "Resource";

        [HorizontalGroup("Titles"), ReadOnly, HideLabel, DisplayAsString]
        public string audioMatLabel = "Audio Material";

        [HorizontalGroup("Vals", 40), HideLabel, ReadOnly]
        public int id;

        [HorizontalGroup("Vals", 240), HideLabel, ReadOnly]
        public string resourceName;

        [HorizontalGroup("Vals"), ReadOnly, HideLabel]
        public string audioMaterialName;

        [DisplayAsString]
        public string extractionAnimStart;

        [DisplayAsString]
        public string extractionAnimEnd;

        [PropertySpace, DisplayAsString, ShowInInspector, BoxGroup]
        public string currentPlayerAnim => GetDominantClipName();
        private AnimationAudio localAnims;

        public override string LabelText => "Extraction Materials";

        private ExtractionMaterialMap materialMap;

        public AHDV_Extraction() : base()
        {
            ExtractionMaterial.OnExtractAudioForLocalPlayer -= OnExtractAudio;
            ExtractionMaterial.OnExtractAudioForLocalPlayer += OnExtractAudio;

            Addressables.LoadAssetAsync<ExtractionMaterialMap>("ScriptableObjects/Audio/ExtractionMaterials").Completed += (handle) =>
            {
                materialMap = handle.Result;
            };
        }

        private void OnExtractAudio(ExtractionRecipeDesc recipe)
        {
            if (recipe == null)
            {
                id = 0;
                resourceName = "???";
                audioMaterialName = "???";
                return;
            }

            id = recipe.Id;
            resourceName = recipe.IsResourceExtract() ? ResourceDesc.Get(recipe.ResourceId).Name : CargoDesc.Get(recipe.CargoId).Name;
            materialMap.TryGetMaterial(id, out audioMaterialName);

            var anims = RecipePerformance.GetWithDefault(recipe.RecipePerformanceId).animationSet;
            extractionAnimStart = anims.StartAnimation;
            extractionAnimEnd = anims.EndAnimation;
        }

        [InfoBox("If you've made a change while the game is running, click this and the change will reflect ingame.")]
        [Button("Runtime Update", ButtonHeight = 30, Icon = SdfIconType.Upload)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin Button")]
        private void RebuildDictionary()
        {
            if (materialMap)
                materialMap.RebuildDictionary();
        }

        private string GetDominantClipName()
        {
            if (!localAnims)
            {
                if (!Player.Local)
                    return null;

                localAnims = Player.Local.GetComponentInChildren<AnimationAudio>();
                if (!localAnims)
                    return null;
            }

            if (localAnims.DominantClip)
                return localAnims.DominantClip.name;

            return null;
        }
    }

    [Serializable]
    [TypeInfoBox("This displays info about the audio material at the player's feet.")]
    public class AHDV_GroundMaterials : AHDebugView
    {
        public bool InWater;

        public bool Indoors;

        [Indent(2)]
        public string InteriorFloorMaterial;

        public bool OnPaving;

        [Indent(2)]
        public string PavingName;

        [DisplayAsString]
        public Spacetime.Biome Biome;

        [PropertySpace, DisplayAsString(FontSize = 16, EnableRichText = true)]
        public string ParamOutput;
        public override string LabelText => "Ground Audio Material";

        private GroundMaterial localPlayerFootstepParamProvider;

        [OnInspectorGUI]
        private void CalculateDebugFields()
        {
            if (!Application.isPlaying || Player.Local == null)
                return;

            if (localPlayerFootstepParamProvider == null)
            {
                var localPlayerFootstepInstance = Audio.FindInstance(inst => inst.ParamProviders.Any(prov => prov is GroundMaterial && prov.EntityID == Player.LocalEntityId));
                localPlayerFootstepParamProvider = localPlayerFootstepInstance.ParamProviders.FirstOrDefault(prov => prov is GroundMaterial) as GroundMaterial;
            }

            if (localPlayerFootstepParamProvider == null)
                return;

            var debugInfo = localPlayerFootstepParamProvider.CalculateDebugValues();

            InWater = debugInfo.InWater;
            Indoors = debugInfo.interiorFloorMaterial != null;
            InteriorFloorMaterial = debugInfo.interiorFloorMaterial;
            OnPaving = debugInfo.Paving != null;
            PavingName = debugInfo.Paving;
            Biome = debugInfo.Biome;

            ParamOutput = $"<b>{localPlayerFootstepParamProvider.StringParam}</b>";
        }
    }

    [Serializable]
    public class AHDV_DragDrop : AHDebugView
    {
        [Serializable]
        private struct RecentItem
        {
            [TableColumnWidth(50)]
            public string Type;
            [TableColumnWidth(120)]
            public string Name;
            [TableColumnWidth(100)]
            public string Tag;
            [TableColumnWidth(200)]
            public string Audio;
        }

        [TableList(AlwaysExpanded = true, IsReadOnly = true), ShowInInspector, HorizontalGroup]
        private List<RecentItem> recentEvents = new();

        public override string LabelText => "Drag & Drops";

        public AHDV_DragDrop() : base()
        {
            DragDropAudio.OnDragAudio -= OnDrag;
            DragDropAudio.OnDropAcceptedAudio -= OnDrop;
            DragDropAudio.OnDragAudio += OnDrag;
            DragDropAudio.OnDropAcceptedAudio += OnDrop;
        }

        private void OnDrop(ItemDesc item, AudioReference audio)
        {
            recentEvents.Insert(0, new RecentItem { Type = "DROP", Name = item.Name, Tag = item.Tag, Audio = audio.IsNull ? "Not set" : audio.Event.Path });
            if (recentEvents.Count > 5)
                recentEvents.RemoveAt(4);
        }

        private void OnDrag(ItemDesc item)
        {
            recentEvents.Insert(0, new RecentItem { Type = "DRAG", Name = item.Name, Tag = item.Tag, Audio = "Generic drag sound" });
            if (recentEvents.Count > 5)
                recentEvents.RemoveAt(4);
        }

        [InfoBox("If you've made a change while the game is running, click this and the change will reflect ingame.")]
        [Button("Runtime Update", ButtonHeight = 30, Icon = SdfIconType.Upload)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin Button")]
        private void RebuildDictionary()
        {
            EventAudio.DragDropAudio?.RebuildDictionary();
        }
    }

    [Serializable]
    public class AHDV_ExtractDepeletion : AHDebugView
    {
        [Serializable]
        private struct RecentItem
        {
            [TableColumnWidth(50)]
            public string RecipeId;
            [TableColumnWidth(120)]
            public string Name;
            [TableColumnWidth(200)]
            public string Audio;
        }

        [TableList(AlwaysExpanded = true, IsReadOnly = true), ShowInInspector, HorizontalGroup]
        private List<RecentItem> recentEvents = new();

        public override string LabelText => "Extract Depletion";

        public AHDV_ExtractDepeletion() : base()
        {
            ExtractDepletionAudio.OnDepleteAudio -= OnDepleteAudio;
            ExtractDepletionAudio.OnDepleteAudio += OnDepleteAudio;
        }

        private void OnDepleteAudio(ExtractionRecipeDesc recipe, ExtractDepletionEntry audioEntry)
        {
            string name = "?";
            if (recipe.IsCargoExtract())
                name = CargoDesc.Get(recipe.CargoId).Name;
            if (recipe.IsResourceExtract())
                name = ResourceDesc.Get(recipe.ResourceId).Name;

            string audio = "Not in list. Refresh list?";
            if (audioEntry != null)
                audio = audioEntry.DepletionAudio.IsNull ? "None" : audioEntry.DepletionAudio.Event.Path;

            recentEvents.Insert(0, new RecentItem { RecipeId = recipe.Id.ToString(), Name = name, Audio = audio });
            if (recentEvents.Count > 5)
                recentEvents.RemoveAt(4);
        }
    }
}