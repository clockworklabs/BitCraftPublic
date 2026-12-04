using BitCraft.Spacetime;
using Motion;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class ActionBar
    {
        public partial class ActionPocket : RishElement<ActionPocketProps, ActionPocketState>, IMountingListener, IPropsListener
        {
            private AbilityBase Ability { get; set; }
            private TweenAnimationId<float> CooldownCountdown { get; set; }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ActionBarState.OnInsert += ActionBarState_OnInsert;
                SpacetimeService.conn.Db.ActionBarState.OnUpdate += ActionBarState_OnUpdate;
                SpacetimeService.conn.Db.ActionBarState.OnDelete += ActionBarState_OnDelete;
                SpacetimeService.conn.Db.AbilityState.OnInsert += AbilityState_OnInsert;
                SpacetimeService.conn.Db.AbilityState.OnUpdate += AbilityState_OnUpdate;
                SpacetimeService.conn.Db.AbilityState.OnDelete += AbilityState_OnDelete;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ActionBarState.OnInsert -= ActionBarState_OnInsert;
                SpacetimeService.conn.Db.ActionBarState.OnUpdate -= ActionBarState_OnUpdate;
                SpacetimeService.conn.Db.ActionBarState.OnDelete -= ActionBarState_OnDelete;
                SpacetimeService.conn.Db.AbilityState.OnInsert -= AbilityState_OnInsert;
                SpacetimeService.conn.Db.AbilityState.OnUpdate -= AbilityState_OnUpdate;
                SpacetimeService.conn.Db.AbilityState.OnDelete -= AbilityState_OnDelete;

                Ability = null;
                CooldownCountdown.Stop();
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(Spacetime.ActionBarState.Get(Props.drawerIndex, Props.slotIndex));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var button = ActionButton.Create(desc: State.desc, cooldown: State.cooldown, action: Sappy.DoAction);
                return DropArea<ActionPocketProps>.Create(
                    dropAction: Sappy.OnPocketDrop,
                    content: DropArea<AbilityDesc>.Create(
                        dropAction: Sappy.OnAbilityDrop,
                        content: DropArea<UIPocketKey>.Create(
                            dropAction: Sappy.OnInventoryPocketDrop,
                            content: State.abilityEntityId <= 0
                                ? GameAction.Create(interactable: true)
                                : Props.locked
                                    ? button
                                    : Draggable<ActionPocketProps>.Create(
                                        content: button,
                                        draggedElement: GameAction.Create(desc: State.desc, visualState: GameAction.VisualState.Display),
                                        info: Props,
                                        dropNowhereAction: Sappy.Clear))));
            }

            [SapTarget]
            private void Clear()
            {
                SpacetimeService.conn.Reducers.AbilityRemove(Props.drawerIndex, Props.slotIndex);
            }

            [SapTarget]
            private void OnPocketDrop(ActionPocketProps otherPocket)
            {
                if (Props.locked) return;
                var other = Spacetime.ActionBarState.Get(otherPocket.drawerIndex, otherPocket.slotIndex);
                var otherAbility = other?.Ability;

                if (otherAbility == null) return;

                var current = Spacetime.ActionBarState.Get(Props.drawerIndex, Props.slotIndex);
                var currentAbility = current?.Ability;

                SpacetimeService.conn.Reducers.AbilitySet(Props.drawerIndex, Props.slotIndex, otherAbility);

                if (currentAbility == null)
                {
                    SpacetimeService.conn.Reducers.AbilityRemove(otherPocket.drawerIndex, otherPocket.slotIndex);
                }
                else
                {
                    SpacetimeService.conn.Reducers.AbilitySet(otherPocket.drawerIndex, otherPocket.slotIndex, currentAbility);
                }
            }

            [SapTarget]
            private void OnAbilityDrop(AbilityDesc desc)
            {
                if (Props.locked || desc.type == AbilityTypeEnum.Unsupported) return;

                SpacetimeService.conn.Reducers.AbilitySet(Props.drawerIndex, Props.slotIndex, desc);
            }

            [SapTarget]
            private void OnInventoryPocketDrop(UIPocketKey pocket)
            {
                if (Props.locked) return;
                var playerInventory = InventoryState.GetByOwner(Player.LocalEntityId, Player.MainInventoryIndex);
                if (pocket.inventoryEntityId != playerInventory.EntityId) return;

                var contents = playerInventory.GetPocketContents(pocket.index);
                if (contents == null || contents.ItemType != ItemType.Item) return;

                if (FoodDesc.TryGet(contents.ItemId, out _))
                {
                    SpacetimeService.conn.Reducers.AbilitySet(Props.drawerIndex, Props.slotIndex, new AbilityType.Eat(contents.ItemId));
                }
                else if (ToolDesc.TryGet(contents.ItemId, out _))
                {
                    SpacetimeService.conn.Reducers.AbilitySet(Props.drawerIndex, Props.slotIndex, new AbilityType.AddToToolbelt(contents.ItemId));
                }
                else if (EquipmentDesc.TryGet(contents.ItemId, out _))
                {
                    if (WeaponDesc.TryGet(contents.ItemId, out _))
                    {
                        SpacetimeService.conn.Reducers.AbilitySet(Props.drawerIndex, Props.slotIndex, new AbilityType.AddToToolbelt(contents.ItemId));
                    }
                    else
                    {
                        SpacetimeService.conn.Reducers.AbilitySet(Props.drawerIndex, Props.slotIndex, new AbilityType.Equip(contents.ItemId));
                    }
                }
                else if (AbilityPlaceablePlace.GetPlaceablePlacementDesc(contents.ItemId) != null)
                {
                    SpacetimeService.conn.Reducers.AbilitySet(Props.drawerIndex, Props.slotIndex, new AbilityType.PlaceablePlace(contents.ItemId));
                }
            }

            private void ActionBarState_OnInsert(EventContext context, Spacetime.ActionBarState row)
            {
                if (row.ActionBarIndex != Props.drawerIndex || row.LocalAbilityIndex != Props.slotIndex) return;
                Setup(row);
            }

            private void ActionBarState_OnUpdate(EventContext context, Spacetime.ActionBarState oldRow, Spacetime.ActionBarState newRow)
            {
                if (newRow.ActionBarIndex != Props.drawerIndex || newRow.LocalAbilityIndex != Props.slotIndex) return;
                Setup(newRow);
            }

            private void ActionBarState_OnDelete(EventContext context, Spacetime.ActionBarState row)
            {
                if (row.ActionBarIndex != Props.drawerIndex || row.LocalAbilityIndex != Props.slotIndex) return;
                Setup((Spacetime.ActionBarState)null);
            }

            private void AbilityState_OnInsert(EventContext context, AbilityState row)
            {
                if (row.EntityId != State.abilityEntityId) return;
                Setup(row);
            }

            private void AbilityState_OnUpdate(EventContext context, AbilityState oldRow, AbilityState newRow)
            {
                if (newRow.EntityId != State.abilityEntityId) return;
                Setup(newRow);
            }

            private void AbilityState_OnDelete(EventContext context, AbilityState row)
            {
                if (row.EntityId != State.abilityEntityId) return;
                Setup((AbilityState)null);
            }

            private void Setup(Spacetime.ActionBarState state) => SetAbilityEntityId(state?.AbilityEntityId ?? 0);

            private void Setup(AbilityState state)
            {
                float cooldown;
                if (state == null)
                {
                    ResetState();
                    return;
                }

                SetDesc(state.Ability);
                var cooldownState = state.Cooldown;
                cooldown = cooldownState.Cooldown - (ServerTime.CurrentTime - (long)cooldownState.Timestamp) * 0.001f;

                CooldownCountdown.Stop();
                SetCooldown(cooldown);
                if (cooldown > 0)
                {
                    CooldownCountdown = DoMotion.Tween(Sappy.GetCooldown, SappyState.SetCooldown, 0, cooldown, Ease.Linear);
                }
            }

            private void SetAbilityEntityId(ulong value)
            {
                if (State.abilityEntityId == value) return;
                RishSetAbilityEntityId(value);
                var abilityState = AbilityState.Get(value);
                Ability = AbilityBase.FromServerType(abilityState?.Ability);
                Setup(abilityState);
            }

            [SapTarget]
            private void DoAction()
            {
                if (Ability == null || State.abilityEntityId <= 0) return;

                if (!Ability.TryExecute(out var error))
                {
                    UIState.ShowBannerNotification(error, NotificationSeverity.ActionDenied);
                }
            }

            [SapTarget(typeof(System.Func<float>))]
            private float GetCooldown() => State.cooldown;
        }

        [RishValueType]
        public struct ActionPocketProps
        {
            public bool locked;
            public byte drawerIndex;
            public byte slotIndex;
        }

        [RishValueType]
        public struct ActionPocketState
        {
            public ulong abilityEntityId;
            public AbilityDesc desc;
            public float cooldown;
        }
    }
}