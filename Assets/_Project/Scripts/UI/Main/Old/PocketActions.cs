using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.Audio;
using BitCraft.Onboarding.New;
using RishUI;
using Sappy;
using System.Data;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    // TODO: Revisit after UI migration is complete
    public static class PocketActions
    {
        private static SapStem<UIPocketKey> OnRegistrationStem { get; } = new();
        public static SapTargets<UIPocketKey> OnRegistration => OnRegistrationStem.Targets;

        private static SapStem<UIPocketKey> OnUnregistrationStem { get; } = new();
        public static SapTargets<UIPocketKey> OnUnregistration => OnUnregistrationStem.Targets;

        private static Dictionary<UIPocketKey, ContextualAction[]> ActionsMap { get; } = new();
        private static List<ContextualAction[]> ActionsPool { get; } = new();

        public static void Register(Pocket pocket)
        {
            var pocketKey = pocket.Props.pocketKey;
            if (ActionsMap.ContainsKey(pocketKey))
            {
                return;
            }

            var actions = GetFromPool();
            foreach (var action in actions)
            {
                action.Init(pocket);
            }

            ActionsMap[pocketKey] = actions;

            OnRegistrationStem.Send(pocketKey);
        }

        public static void Unregister(UIPocketKey pocketKey)
        {
            if (!ActionsMap.ContainsKey(pocketKey))
            {
                return;
            }

            var actions = ActionsMap[pocketKey];
            foreach (var action in actions)
            {
                action.Free();
            }

            ActionsMap.Remove(pocketKey);
            ActionsPool.Add(actions);

            OnUnregistrationStem.Send(pocketKey);
        }

        private static ContextualAction[] GetFromPool()
        {
            ContextualAction[] actions;
            if (ActionsPool.Count > 0)
            {
                var index = ActionsPool.Count - 1;
                actions = ActionsPool[index];
                ActionsPool.RemoveAt(index);
            }
            else
            {
                actions = new ContextualAction[]
                {
                    new PlacePlaceableOption(),
                    new MassPlacePlaceableOption(),
                    new TradeOption(),
                    new TransferOption(),
                    new TransferAllOption(),
                    new AddMaterialOption(),
                    new EquipOption(),
                    new UnequipOption(),
                    new AddToToolbeltOption(),
                    new RemoveFromToolbeltOption(),
                    new VaultOption(),
                    new EatOption(),
                    new AddToActionBarOption(),
                    new ConvertOption(),
                    new ReadOption(),
                    new UseTeleportOption(),
                    new DropOption(),
                    new SupplyClaimOption(),
                    new CompendiumOption(),
                    new SplitStackOption(),
                    new PickUpOption(),
                    new WithdrawFromWalletOption(),
                    new FindTradesFromItemOption(),
                };
            }

            return actions;
        }

        public static int GetActionsCount(UIPocketKey pocketKey) =>
            ActionsMap.TryGetValue(pocketKey, out var actions) ? actions.Length : 0;

        public static IContextualAction GetAction(UIPocketKey pocketKey, int index) =>
            ActionsMap.TryGetValue(pocketKey, out var actions) ? actions[index] : null;

        private static bool TryGetDefaultAction(UIPocketKey pocketKey, out ContextualAction contextualAction)
        {
            contextualAction = null;
            if (!ActionsMap.TryGetValue(pocketKey, out var actions))
            {
                return false;
            }

            foreach (var action in actions)
            {
                if (!action.CanActAsDefaultAction || !action.IsValid())
                {
                    continue;
                }

                contextualAction = action;

                return true;
            }

            return false;
        }

        public static string GetDefaultActionTitle(UIPocketKey pocketKey)
        {
            return !TryGetDefaultAction(pocketKey, out var action) ? string.Empty : action.GetTitle();
        }

        public static void ExecuteDefaultAction(UIPocketKey pocketKey)
        {
            if (!TryGetDefaultAction(pocketKey, out var action) || !action.IsActive())
            {
                return;
            }

            action.PerformAsDefaultAction();
        }
    }

    public interface IContextualAction
    {
        event Action OnUpdate;

        bool IsValid();
        string GetTitle();
        bool IsActive();
        string GetTooltip();
        void Action();
    }

    public abstract class ContextualAction : IContextualAction
    {
        private event Action OnUpdate;
        event Action IContextualAction.OnUpdate
        {
            add => OnUpdate += value;
            remove => OnUpdate -= value;
        }

        public bool CanActAsDefaultAction { get; }

        private bool _wasValid;
        private string _prevTitle;
        private bool _wasActive;
        private string _prevTooltip;

        protected Pocket Pocket { get; private set; }
        protected UIPocketKey PocketKey => Pocket.Props.pocketKey;
        protected ulong InventoryEntityId => PocketKey.inventoryEntityId;
        protected ulong OwnerId => PocketKey.ownerId;
        protected int Index => PocketKey.index;
        protected UIPocketKey.Type Type => PocketKey.type;
        protected int ItemId { get; private set; }
        protected int Quantity { get; private set; }
        protected bool IsLocked { get; private set; }
        protected bool IsCargo { get; private set; }
        protected bool IsInLocalPlayerMainInventory => IsInLocalPlayerAnyInventory && (Type == UIPocketKey.Type.PlayerInventory || IsCargo);
        protected bool IsInLocalPlayerAnyInventory => OwnerId == Player.LocalEntityId;
        protected bool IsHexCoin => !IsCargo && ItemId == 1;

        protected bool IsInWallet =>
            InventoryState.TryGet(InventoryEntityId, out var inventoryState) && inventoryState.IsWallet;

        protected ContextualAction(bool canActAsDefaultAction)
        {
            CanActAsDefaultAction = canActAsDefaultAction;
        }

        public void Init(Pocket pocket)
        {
            SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoriesUpdate;

            Pocket = pocket;

            var inventory = InventoryState.Get(InventoryEntityId);
            IsCargo = inventory?.IsPocketCargo(Index) ?? false;

            if (Type == UIPocketKey.Type.Equipment)
                UpdateEquipment();
            else
                UpdateItemStack(inventory);

            Setup();

            Update();
        }

        public void Free()
        {
            SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoriesUpdate;

            Reset();
        }

        protected abstract void Setup();
        protected abstract void Reset();

        protected void Update()
        {
            var isValid = IsValid();
            var title = GetTitle();
            var isActive = IsActive();
            var tooltip = GetTooltip();

            var dirty = isValid != _wasValid || isActive != _wasActive || !string.Equals(title, _prevTitle) || !string.Equals(tooltip, _prevTooltip);

            _wasValid = isValid;
            _prevTitle = title;
            _wasActive = isActive;
            _prevTooltip = tooltip;

            if (dirty)
            {
                OnUpdate?.Invoke();
            }
        }

        public abstract bool IsValid();
        public abstract string GetTitle();
        public abstract bool IsActive();
        public abstract string GetTooltip();
        public abstract void Action();

        /// <summary>
        /// Default actions are performed with Mouse Clicks.
        /// Some default actions can behaviour differently with modifiers.
        /// For example, [Shift + Click] to Store will send StoreAll instead of Store.
        /// Use this function to override the behaviour.
        /// In contrast, Action() is called by Contextual Menu and will not behave differently based on modifiers.
        /// </summary>
        public virtual void PerformAsDefaultAction()
        {
            Action();
        }

        private void OnInventoriesUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
        {
            // Delete this if statement once equipment is its own inventory.
            if (Type == UIPocketKey.Type.Equipment)
            {
                UpdateEquipment();
                return;
            }

            if (newValue.EntityId != InventoryEntityId)
            {
                return;
            }

            UpdateItemStack(newValue);
        }

        private void UpdateItemStack(InventoryState inventory)
        {
            var pocket = inventory == null || Index < 0 ? null : inventory.Pockets[Index];
            var stack = pocket?.Contents;

            ItemId = stack?.ItemId ?? 0;
            Quantity = stack?.Quantity ?? 0;
            IsLocked = pocket?.Locked ?? false;

            Update();
        }

        // Delete this once equipment becomes its own inventory.
        private void UpdateEquipment()
        {
            ItemId = EquipmentState.GetEquipmentSlots(OwnerId, (int)InventoryEntityId)?[Index]?.ItemId ?? 0;
            Quantity = 1;

            Update();
        }
    }

    public abstract class ContextualAction<S> : ContextualAction where S : unmanaged
    {
        private S _state;
        protected S State
        {
            get => _state;
            set
            {
                if (RishUtils.SmartCompare(_state, value))
                {
                    return;
                }

                _state = value;

                Update();
            }
        }

        protected ContextualAction(bool canActAsDefaultAction) : base(canActAsDefaultAction) { }
    }

    public abstract class ContextualAbility : ContextualAction<ContextualAbility.ContextualAbilityState>
    {
        AbilityBase _ability;
        protected bool ignoreLock;

        protected AbilityBase Ability
        {
            get
            {
                if (_ability == null)
                {
                    _ability = CreatePocketAbility();
                }
                return _ability;
            }
        }

        protected ContextualAbility(bool canActAsDefaultAction, bool ignoreLock = false) : base(canActAsDefaultAction)
        {
            this.ignoreLock = ignoreLock;
        }

        protected abstract AbilityBase CreatePocketAbility();

        protected override void Setup()
        {
            Ability.RegisterEvents();
            Ability.OnUpdated += Refresh;
        }

        protected override void Reset()
        {
            Ability.UnregisterEvents();
            Ability.OnUpdated -= Refresh;
            _ability = null;
        }
        public override string GetTitle() => Ability.Title;

        public override bool IsValid()
        {
            return Ability.IsEnabled();
        }
        public override string GetTooltip()
        {
            if (!ignoreLock && IsLocked)
            {
                return "Pocket is locked";
            }
            if (Ability.Evaluate(out var err))
            {
                return string.Empty;
            }
            return err;
        }

        public override bool IsActive() => Ability.Evaluate(out var _err) && (ignoreLock ? true : !IsLocked);
        public override void Action() => Ability.TryExecute(out var _);

        private void Refresh()
        {
            // This is simply a state change to trigger an UI update. The data is contained in the ability class.
            var state = State;
            state.frameCount = UnityEngine.Time.frameCount;
            State = state;
        }

        public struct ContextualAbilityState
        {
            // This is simply a state change to trigger an UI update. The data is contained in the ability class.
            public int frameCount;
        }
    }

    public class TradeOption : ContextualAbility
    {
        public TradeOption() : base(true) { }

        protected override AbilityBase CreatePocketAbility()
        {
            return new AbilityTrade(Index, InventoryEntityId);
        }
    }

    public class TransferOption : ContextualAbility
    {
        public TransferOption() : base(true) { }

        protected override AbilityBase CreatePocketAbility()
        {
            return new AbilityTransfer(Index, InventoryEntityId);
        }
    }

    public class TransferAllOption : ContextualAbility
    {
        public TransferAllOption() : base(false) { }

        protected override AbilityBase CreatePocketAbility()
        {
            return new AbilityTransferAll(Index, InventoryEntityId);
        }
    }

    public class SupplyClaimOption : ContextualAbility
    {
        public SupplyClaimOption() : base(true) { }

        protected override AbilityBase CreatePocketAbility()
        {
            return new AbilitySupplyClaim(Index, InventoryEntityId);
        }
    }

    public class AddMaterialOption : ContextualAbility
    {
        protected override AbilityBase CreatePocketAbility()
        {
            return new AbilityAddMaterial(Index, InventoryEntityId);
        }

        public AddMaterialOption() : base(false) { }
    }

    public class EquipOption : ContextualAbility
    {
        public EquipOption() : base(true) { }

        protected override AbilityBase CreatePocketAbility()
        {
            return new AbilityEquip(Index, InventoryEntityId, Type);
        }
    }

    public class UnequipOption : ContextualAbility
    {
        public UnequipOption() : base(true) { }

        protected override AbilityBase CreatePocketAbility()
        {
            return new AbilityUnequip(Index, Type, (int)InventoryEntityId);
        }
    }


    public class AddToToolbeltOption : ContextualAbility
    {
        public AddToToolbeltOption() : base(true) { }

        protected override AbilityBase CreatePocketAbility()
        {
            return new AbilityAddToToolbelt(Index, InventoryEntityId);
        }
    }

    public class RemoveFromToolbeltOption : ContextualAbility
    {
        public RemoveFromToolbeltOption() : base(true) { }

        protected override AbilityBase CreatePocketAbility()
        {
            return new AbilityRemoveFromToolbelt(Index, InventoryEntityId);
        }
    }

    public class AddToActionBarOption : ContextualAbility
    {
        public AddToActionBarOption() : base(false) { }

        public override bool IsValid() => !IsCargo && base.IsValid();

        protected override AbilityBase CreatePocketAbility()
        {
            return new AbilityAddToActionBar(ItemId);
        }
    }

    public class VaultOption : ContextualAbility
    {
        public VaultOption() : base(true) { }

        protected override AbilityBase CreatePocketAbility()
        {
            return new AbilityVault(Index, InventoryEntityId);
        }
    }

    public class EatOption : ContextualAbility
    {
        public EatOption() : base(true) { }

        protected override AbilityBase CreatePocketAbility()
        {
            return new AbilityEat(Index, InventoryEntityId);
        }
    }

    public class ConvertOption : ContextualAbility
    {
        public ConvertOption() : base(true) { }

        protected override AbilityBase CreatePocketAbility()
        {
            return new AbilityConvert(Index, InventoryEntityId, Type);
        }
    }

    public class ReadOption : ContextualAbility
    {
        public ReadOption() : base(true) { }

        protected override AbilityBase CreatePocketAbility()
        {
            return new AbilityRead(Index, InventoryEntityId);
        }
    }

    public class UseTeleportOption : ContextualAbility
    {
        public UseTeleportOption() : base(true) { }

        protected override AbilityBase CreatePocketAbility()
        {
            return new AbilityTeleportFromItem(Index, InventoryEntityId);
        }
    }


    public class DropOption : ContextualAbility
    {
        public DropOption() : base(false) { }

        protected override AbilityBase CreatePocketAbility()
        {
            return new AbilityDrop(Index, InventoryEntityId, Type);
        }
    }

    public class CompendiumOption : ContextualAbility
    {
        public CompendiumOption() : base(false, ignoreLock: true) { }

        protected override AbilityBase CreatePocketAbility()
        {
            return new AbilityCompendium(Index, InventoryEntityId, Type);
        }
    }

    public class SplitStackOption : ContextualAbility
    {
        public SplitStackOption() : base(false) { }

        protected override AbilityBase CreatePocketAbility()
        {
            return new AbilitySplitStack(Index, InventoryEntityId, Type);
        }
    }

    public class PickUpOption : ContextualAbility
    {
        public PickUpOption() : base(false) { }

        protected override AbilityBase CreatePocketAbility()
        {
            return new AbilityPickUp(Index, InventoryEntityId);
        }
    }

    public class WithdrawFromWalletOption : ContextualAbility
    {
        public WithdrawFromWalletOption() : base(false) { }

        protected override AbilityBase CreatePocketAbility()
        {
            return new AbilityWithdrawFromWallet(InventoryEntityId);
        }
    }

    public class FindTradesFromItemOption : ContextualAbility
    {
        public FindTradesFromItemOption() : base(false) { }

        protected override AbilityBase CreatePocketAbility()
        {
            return new AbilityFindTrades(Index, InventoryEntityId);
        }
    }

    public class PlacePlaceableOption : ContextualAbility
    {
        public PlacePlaceableOption() : base(false) { }

        protected override AbilityBase CreatePocketAbility()
        {
            return new AbilityPlaceablePlace(Index, InventoryEntityId);
        }
    }

    public class MassPlacePlaceableOption : ContextualAbility
    {
        public MassPlacePlaceableOption() : base(false) { }

        protected override AbilityBase CreatePocketAbility()
        {
            return new AbilityPlaceablePlace(Index, InventoryEntityId, massPlace: true);
        }
    }

    public struct FindTradesFromItemOptionState
    {
    }

}