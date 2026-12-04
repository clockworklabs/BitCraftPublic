using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using UnityEngine.InputSystem;

namespace BitCraft.UI.Randy
{
    public partial class PlayerStatusHUD
    {
        public partial class Portrait : RishElement<NoProps, PortraitState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                UserPrefs.KeybindingChanged += UserPrefs_OnKeybindingChanged;
                Player.Local.IsRpWalkingChanged += OnRpWalkingChange;
                SpacetimeService.conn.Db.ThreatState.OnInsert += OnThreatInsert;
                SpacetimeService.conn.Db.ThreatState.OnUpdate += OnThreatUpdate;
                SpacetimeService.conn.Db.ThreatState.OnDelete += OnThreatDelete;

                Setup();
            }
            void IMountingListener.ElementWillUnmount()
            {
                UserPrefs.KeybindingChanged -= UserPrefs_OnKeybindingChanged;
                Player.Local.IsRpWalkingChanged -= OnRpWalkingChange;
                SpacetimeService.conn.Db.ThreatState.OnInsert -= OnThreatInsert;
                SpacetimeService.conn.Db.ThreatState.OnUpdate -= OnThreatUpdate;
                SpacetimeService.conn.Db.ThreatState.OnDelete -= OnThreatDelete;
            }

            protected override Element Render() => SmallTooltip.Create(
                content: Div.Create(
                    className: new ClassName
                    {
                        "ps-portrait-container",
                        "position-absolute",
                        "bottom-0",
                        "left-50",
                        "translate-x",
                        "mb-n2"
                    },
                    children: new Children
                    {
                        Image.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                State.combatCount > 0
                                    ? "tint-red"
                                    : "tint-white"
                            },
                            spriteAddress: "UI/player-profile-container"),
                        Div.Create(
                            className: new ClassName
                            {
                                "ps-portrait-mask",
                                "overflow-hidden",
                                "position-absolute"
                            },
                            children: PortraitImage.Create(className: "ps-portrait", entityId: Player.LocalEntityId)),
                        State.isRpWalking
                            ? SimpleTooltip.Create(
                                title: "RP Walk",
                                text: State.hotkey,
                                horizontalStack: true,
                                content: AbstractButton.Create(
                                    action: Sappy.ToggleRpWalk,
                                    normal: Div.Create(
                                        className: new ClassName
                                        {
                                            "position-absolute",
                                            "left-50",
                                            "top-0",
                                            "translate-middle"
                                        },
                                        children: new Children
                                        {
                                            Div.Create(
                                                className: new ClassName
                                                {
                                                    "ps-badge",
                                                    "p-h1",
                                                    "bg-lime",
                                                    "position-absolute",
                                                    "left-50",
                                                    "top-50",
                                                    "translate-middle",
                                                    "pointer-detection"
                                                },
                                                children: Div.Create(className: new ClassName
                                                {
                                                    "flex-grow-1",
                                                    "bg-green"
                                                })),
                                            Icon.Create(size: 1, symbol: BasicIcons.Sprint)
                                        })))
                            : Element.Null,
                        State.awareCount > 0
                            ? Div.Create(
                                className: new ClassName
                                {
                                    "ps-badge-container",
                                    "position-absolute",
                                    "left-50",
                                    "translate-middle"
                                },
                                children: new Children
                                {
                                    Div.Create(
                                        className: new ClassName
                                        {
                                            "ps-badge",
                                            "p-h1",
                                            State.combatCount > 0 ? "bg-pink" : "bg-mustard",
                                            "position-absolute",
                                            "left-50",
                                            "top-50",
                                            "translate-middle"
                                        },
                                        children: Div.Create(className: new ClassName
                                        {
                                            "flex-grow-1",
                                            State.combatCount > 0 ? "bg-red" : "bg-yellow"
                                        })),
                                    Icon.Create(size: 1, symbol: State.combatCount > 0 ? BasicIcons.CrossSwords : BasicIcons.Eye)
                                })
                            : Element.Null
                    }));

            private void UserPrefs_OnKeybindingChanged(InputAction inputAction)
            {
                if (inputAction == HotkeysActions.BasicControls.ToggleRPWalk)
                {
                    SetupHotkey(inputAction);
                }
            }

            [SapTarget]
            private void ToggleRpWalk()
            {
                Player.Local.IsRpWalking = false; //Button only visible when value is true
            }

            private void Setup()
            {
                SetupHotkey(HotkeysActions.BasicControls.ToggleRPWalk);
                SetIsRpWalking(Player.Local.IsRpWalking);

                var awareCount = 0;
                var combatCount = 0;
                foreach (var state in SpacetimeService.conn.Db.ThreatState.Iter())
                {
                    if (state.TargetEntityId == Player.LocalEntityId)
                    {
                        awareCount++;
                        if (state.Threat > 0)
                        {
                            combatCount++;
                        }
                    }
                }

                SetAwareCount(awareCount);
                SetCombatCount(combatCount);
            }

            private void OnRpWalkingChange() => SetIsRpWalking(Player.Local.IsRpWalking);

            private void OnThreatInsert(EventContext ctx, ThreatState insertedValue)
            {
                if (insertedValue.TargetEntityId != Player.LocalEntityId) return;

                SetAwareCount(State.awareCount + 1);
                if (insertedValue.Threat > 0)
                {
                    SetCombatCount(State.combatCount + 1);
                }
            }
            private void OnThreatUpdate(EventContext ctx, ThreatState oldValue, ThreatState newValue)
            {
                if (newValue.TargetEntityId == oldValue.TargetEntityId)
                {
                    if (newValue.TargetEntityId != Player.LocalEntityId) return;

                    var wasInCombat = oldValue.Threat > 0;
                    var isInCombat = newValue.Threat > 0;

                    if (wasInCombat == isInCombat) return;

                    if (wasInCombat)
                    {
                        SetCombatCount(State.combatCount - 1);
                    }
                    else
                    {
                        SetCombatCount(State.combatCount + 1);
                    }
                }
                else
                {
                    if (newValue.TargetEntityId == Player.LocalEntityId)
                    {
                        SetAwareCount(State.awareCount + 1);
                        if (newValue.Threat > 0)
                        {
                            SetCombatCount(State.combatCount + 1);
                        }
                    }
                    else if (oldValue.TargetEntityId == Player.LocalEntityId)
                    {
                        SetAwareCount(State.awareCount - 1);
                        if (oldValue.Threat > 0)
                        {
                            SetCombatCount(State.combatCount - 1);
                        }
                    }
                }
            }
            private void OnThreatDelete(EventContext ctx, ThreatState deletedValue)
            {
                if (deletedValue.TargetEntityId != Player.LocalEntityId) return;

                SetAwareCount(State.awareCount - 1);
                if (deletedValue.Threat > 0)
                {
                    SetCombatCount(State.combatCount - 1);
                }
            }

            private void SetupHotkey(InputAction inputAction) => SetHotkey(InputActionUtils.GetIconDisplayString(inputAction));
        }

        [RishValueType]
        public struct PortraitState
        {
            public RishString hotkey;
            public bool isRpWalking;
            public int awareCount;
            public int combatCount;
        }
    }
}