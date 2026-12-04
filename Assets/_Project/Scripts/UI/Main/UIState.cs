using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public enum UIMode // TODO: Remove after UI style rework, currently used to hide new UI during loading screen
    {
        Active,
        GameViewHidden,
        Disabled
    }

    // This is for Unique Modals only. Do not extend this enum for interior modals.
    // There can be only one Unique Modal open of each time.
    // Unique Modals should have a hotkey to open and be universal, not depend on player location or state.
    public enum ModalType : ushort
    {
        None,
        Vault,
        Character,
        Build,
        Inventory,
        Compendium,
        Social,
        Claims,
        Options,
        Chat,
        PlayerVote,
        CheatModal,
        UserModeration,
        Achievements,
        Empire,
        Placeholder,
        TradeFinder,
        EmblemEditor,
        TravelerTasks,
        SetPlayerNickname, // TODO: Not a Unique Modal.
        ArbitraryClaim,
        Abilities,
        QuestLog,
        SkillRecoveryModal, // TODO: Not a Unique Modal.
        News,
        Count, // Is used to do Enums.Count for this enum type
        Alert, // Not a Unique Modal. Leave this after Count.
        OnboardingHint, // Not a Unique Modal. Leave this after Count.
        OnboardingControlScheme, // Not a Unique Modal. Leave this after Count.
        OnboardingStuckPopup, // Not a Unique Modal. Leave this after Count.
        LabelInspectionModal, // Not a Unique Modal. Leave this after Count.
        QuestItemHandInConfirmation, // Not a Unique Modal. Leave this after Count.
    }

    public enum TogglableUI : ushort // TODO: Remove after UI style rework, each element should know by itself
    {
        ActionBar,
        HUD,
        TopRightArea,
        PlayerArea,
        Count,
        None
    }

    // Static class used to keep track of the following state:
    // - open/closed modals
    // - open/closed dialogues
    // - open/closed hud elements (e.g target/action bar/etc.)
    // - tutorial state (e.g. show hotkey for button)
    // And send events when the state changes
    public static partial class UIState
    {
        static UIState()
        {
            // Initialize togglebleUI. First set all to true since the
            // vast majority are on by default
            for (var i = 0; i != (ushort)TogglableUI.Count; ++i)
            {
                TogglableUIOnState[i] = true;
            }

            // Overwrite any Toggleable UI that is off by default
            // Example: TogglableUIOnState[(ushort)TogglableUI.PlayerArea] = false;

            Dimensions.OnAfterDimensionChanged += Dimensions_OnAfterDimensionChanged;
        }

        #region Events

        public static event Action OnModeChanged;
        public static event Action OnModalsStateChanged;
        public static event Action OnModalTutorialStateChanged;
        public static event Action OnTogglableUIStateChanged;
        public static event Action OnPlayerTargetChanged;
        public static event Action<string, NotificationSeverity> OnBannerNotification;
        public static event Action OnInteriorsStateChanged;
        public static event Action<Takeover> OnTakeover;

        public static event Action<Vector3, List<ContextualEntry>, Action> OnWorldContextMenu;

        // WorldSpaceCallToActions
        public static event Action OnCallToActionsStateChange;

        // ProgressiveActions
        public static event Action<ActionProgress> OnActionProgress;

        public static event Action<ulong> OnWindowRefocus;

        #endregion

        #region State

        private static UIMode Mode { get; set; }

        private static readonly bool[] ModalsOpenState = new bool[(ushort)ModalType.Count];
        private static readonly Dictionary<ModalType, HashSet<ulong>> ModalParents = new();

        // object used to pass props when opening a modal. It can occasionally happen
        // that we want to open a unique modal (e.g. claims) and pass some props based
        // on the current context of the game
        private static Dictionary<ModalType, object> ModalProps { get; set; } = new();

        /// <summary>
        /// Sticky modals persist when all UI is closed.
        /// </summary>
        private static HashSet<byte> _stickyModals = new();

        public static ModalType ModalTutorial { get; private set; } = ModalType.None;

        private static readonly bool[] TogglableUIOnState = new bool[(ushort)TogglableUI.Count];

        public static ulong PlayerTarget { get; private set; }

        private const int MaxInteriorsCount = 9;

        // private static ulong[] Interiors { get; } = new ulong[MaxInteriorsCount];
        private static ulong[] Interiors { get; } = new ulong[MaxInteriorsCount];
        public static IEnumerable<ulong> InteriorsIter => Interiors;
        public static int InteriorsCount { get; private set; }

        public static bool ShowingInterior => InteriorsCount > 0;

        public static bool CloseInteriorFirst { get; set; }

        // WorldSpaceCallToActions
        public static int CallToActionsCount => WorldSpaceCallToActions.Count;
        public static WorldSpaceCallToAction GetCallToAction(int index) => WorldSpaceCallToActions.Get(index);

        // ProgressiveActions
        public static ActionProgress GetCurrentActionProgress() => ProgressiveActions.Current;

        public static bool IsInspectEntityModifierDown { get; private set; }

        public static event Action<bool> OnInspectEntityModifierChanged;

        private static readonly List<ulong> FocusedInventories = new();

        public static event Action OnFocusedInventoriesChanged;

        #endregion

        public static void ActivateUI() => SetMode(UIMode.Active);
        public static void DeactivateUI() => SetMode(UIMode.Disabled);
        public static void HideGameView() => SetMode(UIMode.GameViewHidden);

        private static void SetMode(UIMode mode)
        {
            Mode = mode;

            OnModeChanged?.Invoke();
        }

        public static bool IsActive() => Mode == UIMode.Active;
        public static bool IsDisabled() => Mode == UIMode.Disabled;

        public static int GetOpenModalsCount()
        {
            var count = 0;
            for (var i = 0; i != ModalsOpenState.Length; ++i)
            {
                if (ModalsOpenState[i])
                {
                    ++count;
                }
            }

            return count;
        }

        public static bool IsOpen(ModalType modalType)
        {
            return ModalsOpenState[(ushort)modalType];
        }

        public static bool IsOn(TogglableUI type)
        {
            return TogglableUIOnState[(ushort)type];
        }

        public static void Open(ModalType modalType, object props = null)
        {
            if (FullScreenContext.IsOpen)
            {
                FullScreenContext.CloseAll();
            }

            if (props != null)
            {
                ModalProps[modalType] = props;
            }

            SetModalState(modalType, true);
        }

        public static void Close(ModalType modalType)
        {
            if (ModalProps.ContainsKey(modalType))
            {
                ModalProps.Remove(modalType);
            }

            RemoveStickyModal(modalType);

            SetModalState(modalType, false);
        }

        public static void CloseAllModals()
        {
            for (int i = 0, n = (int)ModalType.Count; i < n; ++i)
            {
                var modalType = (ModalType)i;
                if (_stickyModals.Contains((byte)modalType)) continue;
                Close(modalType);
            }
        }

        public static void OpenDependency(ModalType modalType, ulong parent)
        {
            if (!ModalParents.TryGetValue(modalType, out var parents))
            {
                parents = new HashSet<ulong>();
                ModalParents[modalType] = parents;
            }

            if (IsOpen(modalType) && parents.Count <= 0)
            {
                return;
            }

            parents.Add(parent);

            Open(modalType);
        }

        private static void CloseDependencies(ulong parent)
        {
            for (int i = 0, n = (int)ModalType.Count; i < n; i++)
            {
                var modalType = (ModalType)i;
                if (!ModalParents.TryGetValue(modalType, out var parents) || !parents.Contains(parent))
                {
                    continue;
                }

                parents.Remove(parent);

                if (parents.Count <= 0)
                {
                    Close(modalType);
                }
            }
        }

        public static bool ModalPropsSet<P>(ModalType modalType) where P : struct =>
            ModalProps.TryGetValue(modalType, out var p) && p is P;

        public static bool TryModalProps<P>(ModalType modalType, out P props) where P : struct
        {
            props = Defaults.GetValue<P>();

            if (!ModalProps.TryGetValue(modalType, out var p) || p is not P typedProps)
            {
                return false;
            }

            props = typedProps;

            return true;
        }

        public static P GetModalPropsOrDefault<P>(ModalType modalType) where P : struct
        {
            if (!ModalProps.TryGetValue(modalType, out var p) || p is not P props)
            {
                return Defaults.GetValue<P>();
            }

            return props;
        }

        public static void Toggle(ModalType modalType) => SetModalState(modalType, !ModalsOpenState[(ushort)modalType]);

        private static void SetModalState(ModalType modalType, bool state)
        {
            if (!modalType.CanOpen())
            {
                return;
            }

            var oldState = ModalsOpenState[(ushort)modalType];
            ModalsOpenState[(ushort)modalType] = state;
            if (state)
            {
                // Modal will be closed by ESC in priority
                CloseInteriorFirst = false;
            }
            else
            {
                if (ModalParents.TryGetValue(modalType, out var parents))
                {
                    parents.Clear();
                }
            }

            OnModalsStateChanged?.Invoke();

            // Not pretty, but we let claims + empire need to raise these events themselves. If we're not part of a claim
            // or empire, and the player hits the shortcut key to open either, we don't want to play the sound.
            if (modalType is not ModalType.Claims and not ModalType.Empire && state != oldState)
            {
                PopupEvents.RaiseModalEvent(modalType, state);
            }
        }

        public static void SetOnOff(TogglableUI type, bool onOff)
        {
            TogglableUIOnState[(ushort)type] = onOff;
            OnTogglableUIStateChanged?.Invoke();
        }

        public static void Toggle(TogglableUI type)
        {
            TogglableUIOnState[(ushort)type] = !TogglableUIOnState[(ushort)type];
            OnTogglableUIStateChanged?.Invoke();
        }

        public static void ShowModalTutorial(ModalType modalType)
        {
            ModalTutorial = modalType;
            OnModalTutorialStateChanged?.Invoke();
        }

        public static void SetPlayerTarget(ulong entityId)
        {
            if (PlayerTarget == entityId)
            {
                return;
            }

            PlayerTarget = entityId;
            OnPlayerTargetChanged?.Invoke();
        }

        public static void ShowBannerNotification(string notification, NotificationSeverity severity)
        {
            Log.Warning($"Banner notification ({severity}):\r\n{notification}");
            OnBannerNotification?.Invoke(notification, severity);
        }

        public static void OpenInterior(ulong entityId)
        {
            // AA: Maybe this should be moved to the caller, not sure...
            if (BitCraft.Spacetime.BuildingState.TryGet(entityId, out var building))
            {
                var desc = building.Description;
                if (desc.HasCategory(BitCraft.Spacetime.BuildingCategory.Bed))
                {
                    RequestManager.Shared.Sleep();
                    return;
                }

                // Discover all trade orders
                if (desc.HasCategory(BuildingCategory.Barter) || desc.HasCategory(BuildingCategory.TradingPost))
                {
                    var orders = SpacetimeService.conn.Db.TradeOrderState.ShopEntityId.Filter(entityId);
                    var newOrders = orders.Where(order => Discovery.CanDiscoverEntity(order.EntityId)).Select(order => order.EntityId).ToList();
                    Discovery.RequestDiscovery(newOrders);
                }
            }

            if (ConstructionController.InConstructionMode)
            {
                ConstructionController.ExitConstructionMode();
            }

            if (FocusInterior(entityId))
            {
                return;
            }

            for (var i = Interiors.Length - 1; i > 0; i--)
            {
                Interiors[i] = Interiors[i - 1];
            }

            Interiors[0] = entityId;

            InteriorsCount = Mathf.Min(InteriorsCount + 1, MaxInteriorsCount);

            // Interior will be closed by ESC in priority
            CloseInteriorFirst = true;
            OnInteriorsStateChanged?.Invoke();
        }

        public static void OpenInteriorNextFrame(ulong entityId)
        {
            SharedGameObject.Instance.StartCoroutine(OpenInteriorNextFrameCoroutine(entityId));
        }

        private static System.Collections.IEnumerator OpenInteriorNextFrameCoroutine(ulong entityId)
        {
            yield return null;
#if UNITY_EDITOR //Make sure game isn't shutting down
            if (SharedGameObject.Instance != null)
#endif
            {
                OpenInterior(entityId);
            }
        }

        public static void CloseAllOpenInteriors()
        {
            for (int i = InteriorsCount - 1; i >= 0; i--)
            {
                CloseInterior(Interiors[i]);
            }
        }

        public static void CloseInterior(ulong entityId)
        {
            if (entityId == 0)
            {
                return;
            }

            var deleted = false;
            for (int i = 0, n = Interiors.Length; i < n; i++)
            {
                if (deleted || Interiors[i] == entityId)
                {
                    deleted = true;
                    if (i < n - 1)
                    {
                        Interiors[i] = Interiors[i + 1];
                    }
                    else
                    {
                        Interiors[i] = 0;
                    }
                }
            }

            if (!deleted)
            {
                return;
            }

            CloseDependencies(entityId);

            if (deleted)
            {
                InteriorsCount--;
            }

            OnInteriorsStateChanged?.Invoke();
        }

        public static bool FocusInterior(ulong entityId)
        {
            var found = false;
            for (var i = InteriorsCount - 1; i >= 0; i--)
            {
                if (found || Interiors[i] == entityId)
                {
                    found = true;
                    if (i > 0)
                    {
                        Interiors[i] = Interiors[i - 1];
                    }
                }
            }

            if (!found)
            {
                return false;
            }

            Interiors[0] = entityId;

            OnWindowRefocus?.Invoke(entityId);
            OnInteriorsStateChanged?.Invoke();

            return true;
        }

        public static ulong GetLastInterior() => InteriorsCount > 0 ? Interiors[0] : 0;

        public static ulong GetInterior(int index) => index >= 0 && index < InteriorsCount ? Interiors[index] : throw new IndexOutOfRangeException();
        public static bool IsInteriorOpen(ulong entityId) => Interiors.Any(id => id == entityId);

        public static void ShowTakeover(Takeover takeover) => OnTakeover?.Invoke(takeover);

        // TODO: We can remove onClose after removing the world hex selector
        public static void ShowWorldContextMenu(Vector3 screenPosition, List<ContextualEntry> entries, Action onClose) => OnWorldContextMenu?.Invoke(screenPosition, entries, onClose);

        public static void ShowCallToAction(ulong owner, SmallHexTile hexTile, Controls controls) => WorldSpaceCallToActions.ShowCallToAction(owner, hexTile, controls);
        public static void HideCallToAction(ulong owner) => WorldSpaceCallToActions.HideCallToAction(owner);

        public static void ShowActionProgress(ActionProgress progress) => ProgressiveActions.ShowProgress(progress);
        public static void HideActionProgress() => ProgressiveActions.HideProgress();

        public static void SetInspectEntityModifier(bool isDown)
        {
            IsInspectEntityModifierDown = isDown;

            OnInspectEntityModifierChanged?.Invoke(isDown);
        }

        public static bool DisplayThreat { get; private set; }
        public static Action OnToggleThreat;

        public static void ToggleThreat()
        {
            DisplayThreat = !DisplayThreat;
            OnToggleThreat?.Invoke();
        }

        public static void AddStickyModal(ModalType modalType)
        {
            _stickyModals.Add((byte)modalType);
        }

        public static void RemoveStickyModal(ModalType modalType)
        {
            _stickyModals.Remove((byte)modalType);
        }

        private static void Dimensions_OnAfterDimensionChanged(DimensionDescriptionState sourceDimension, DimensionDescriptionState targetDimension) => CloseAllOpenInteriors();

        public static void FocusInventory(ulong guid, bool lowPriority = false)
        {
            var previousFocusedInventories = GetFocusedInventories().ToArray();
            var existingIndex = FocusedInventories.IndexOf(guid);

            if (existingIndex >= 0)
            {
                FocusedInventories.RemoveAt(existingIndex);
            }

            if (lowPriority)
            {
                FocusedInventories.Insert(0, guid);
            }
            else
            {
                FocusedInventories.Add(guid);
            }

            if (!previousFocusedInventories.SequenceEqual(GetFocusedInventories()))
            {
                OnFocusedInventoriesChanged?.Invoke();
            }
        }

        public static void UnfocusInventory(ulong guid)
        {
            if (FocusedInventories.Remove(guid))
            {
                OnFocusedInventoriesChanged?.Invoke();
            }
        }

        public static bool IsFocusedInventory(ulong guid) => FocusedInventories.Count >= 2 && GetFocusedInventories().Contains(guid);

        public static IEnumerable<ulong> GetFocusedInventories() => FocusedInventories.TakeLast(2);
    }
}