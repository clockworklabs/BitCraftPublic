using BitCraft.StaticData;
using BitCraft.UI.Randy;
using UnityEngine.AddressableAssets;

namespace BitCraft.Audio
{
    public static class EventAudio
    {
        public static ButtonAudio ButtonAudio { get; private set; }
        public static PopupAudio PopupAudio { get; private set; }
        public static ItemGainAudio ItemGainedAudio { get; private set; }
        public static DragDropAudio DragDropAudio { get; private set; }
        public static EquipActionAudio EquipAudio { get; private set; }
        public static MapAudio MapAudio { get; private set; }
        public static CraftAudio CraftAudio { get; private set; }
        public static DialogueAudio DialogueAudio { get; private set; }
        public static PlayerActionsAudio PlayerActionsAudio { get; private set; }
        public static ExtractDepletionAudio ExtractDepletionAudio { get; private set; }
        public static RuinsCollapseAudio RuinsCollapseAudio { get; private set; }
        public static InteriorTransitionAudio InteriorTransitionAudio { get; private set; }
        public static DeathAudio DeathAudio { get; private set; }
        public static TreeFellingAudio TreeFellingAudio { get; private set; }
        public static WispEventsAudio WispEventsAudio { get; private set; }
        public static LoginScreenAudio LoginScreenAudio { get; private set; }
        public static LevelupAudio LevelupAudio { get; private set; }
        public static SiegeEventsAudio SiegeEventsAudio { get; private set; }
        public static CombatActionAudio CombatActionAudio { get; private set; }
        public static RecipePerformanceAudio RecipePerformanceAudio { get; private set; }
        public static TerraformAudio TerraformAudio { get; private set; }

        private static InputFieldAudio inputAudio;

        public static void InitPreConnect()
        {
            Addressables.LoadAssetAsync<ButtonAudioMap>("ScriptableObjects/Audio/ButtonMap").Completed += (handle) =>
            {
                ButtonAudio = new ButtonAudio(handle.Result);
            };

            Addressables.LoadAssetAsync<LoginScreenAudioMap>("ScriptableObjects/Audio/LoginScreenAudioMap").Completed += (handle) =>
            {
                LoginScreenAudio = new LoginScreenAudio(handle.Result);
            };

            Addressables.LoadAssetAsync<InputFieldAudio>("ScriptableObjects/Audio/InputFieldAudio").Completed += (handle) =>
            {
                inputAudio = handle.Result;
                AbstractInputField.OnChanged += InputFieldChanged;
            };
        }

        public static void InitPostConnect()
        {
            Addressables.LoadAssetAsync<PopupAudioMap>("ScriptableObjects/Audio/PopupMap").Completed += (handle) =>
            {
                PopupAudio = new PopupAudio(handle.Result);
            };

            Addressables.LoadAssetAsync<ItemGainMap>("ScriptableObjects/Audio/ItemGainMap").Completed += (handle) =>
            {
                ItemGainedAudio = new ItemGainAudio(handle.Result);
            };

            Addressables.LoadAssetAsync<DragDropAudioMap>("ScriptableObjects/Audio/DragDropAudioMap").Completed += (handle) =>
            {
                DragDropAudio = new DragDropAudio(handle.Result);
            };

            Addressables.LoadAssetAsync<EquipActionAudioMap>("ScriptableObjects/Audio/EquipActionAudioMap").Completed += (handle) =>
            {
                EquipAudio = new EquipActionAudio(handle.Result);
            };

            Addressables.LoadAssetAsync<MapAudioMap>("ScriptableObjects/Audio/MapAudioMap").Completed += (handle) =>
            {
                MapAudio = new MapAudio(handle.Result);
            };

            Addressables.LoadAssetAsync<CraftAudioMap>("ScriptableObjects/Audio/CraftAudioMap").Completed += (handle) =>
            {
                CraftAudio = new CraftAudio(handle.Result);
            };

            Addressables.LoadAssetAsync<DialogueAudioMap>("ScriptableObjects/Audio/DialogueAudioMap").Completed += (handle) =>
            {
                DialogueAudio = new DialogueAudio(handle.Result);
            };

            Addressables.LoadAssetAsync<PlayerActionsAudioMap>("ScriptableObjects/Audio/PlayerActionsAudioMap").Completed += (handle) =>
            {
                PlayerActionsAudio = new PlayerActionsAudio(handle.Result);
            };

            Addressables.LoadAssetAsync<ExtractDepletionAudioMap>("ScriptableObjects/Audio/ExtractDepletionAudioMap").Completed += (handle) =>
            {
                ExtractDepletionAudio = new ExtractDepletionAudio(handle.Result);
            };

            Addressables.LoadAssetAsync<RuinsCollapseAudioMap>("ScriptableObjects/Audio/RuinsCollapseAudioMap").Completed += (handle) =>
            {
                RuinsCollapseAudio = new RuinsCollapseAudio(handle.Result);
            };

            Addressables.LoadAssetAsync<InteriorTransitionAudioMap>("ScriptableObjects/Audio/InteriorTransitionAudioMap").Completed += (handle) =>
            {
                InteriorTransitionAudio = new InteriorTransitionAudio(handle.Result);
            };

            Addressables.LoadAssetAsync<DeathAudioMap>("ScriptableObjects/Audio/DeathAudioMap").Completed += (handle) =>
            {
                DeathAudio = new DeathAudio(handle.Result);
            };

            Addressables.LoadAssetAsync<TreeFellingAudioMap>("ScriptableObjects/Audio/TreeFellingAudioMap").Completed += (handle) =>
            {
                TreeFellingAudio = new TreeFellingAudio(handle.Result);
            };

            Addressables.LoadAssetAsync<WispEventsAudioMap>("ScriptableObjects/Audio/WispEventsAudioMap").Completed += (handle) =>
            {
                WispEventsAudio = new WispEventsAudio(handle.Result);
            };

            Addressables.LoadAssetAsync<LevelupAudioMap>("ScriptableObjects/Audio/LevelupAudioMap").Completed += (handle) =>
            {
                LevelupAudio = new LevelupAudio(handle.Result);
            };

            Addressables.LoadAssetAsync<SiegeEventsAudioMap>("ScriptableObjects/Audio/SiegeEventsAudioMap").Completed += (handle) =>
            {
                SiegeEventsAudio = new SiegeEventsAudio(handle.Result);
            };

            Addressables.LoadAssetAsync<CombatActionAudioMap>("ScriptableObjects/Audio/CombatActionAudioMap").Completed += (handle) =>
            {
                CombatActionAudio = new CombatActionAudio(handle.Result);
            };

            RecipePerformanceAudio = new RecipePerformanceAudio();

            Addressables.LoadAssetAsync<TerraformAudioMap>("ScriptableObjects/Audio/TerraformAudioMap").Completed += (handle) =>
            {
                TerraformAudio = new TerraformAudio(handle.Result);
            };
        }

        private static void InputFieldChanged()
        {
            if (!inputAudio.SoundPerKeystroke.IsNull)
                Audio.PlayOneShot(inputAudio.SoundPerKeystroke);
        }
    }
}