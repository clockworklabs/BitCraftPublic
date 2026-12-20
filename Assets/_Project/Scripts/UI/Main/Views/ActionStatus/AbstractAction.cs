using BitCraft.Spacetime;
using RishUI;
using Roots;
using UnityEngine;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class ActionStatus
    {
        public partial class AbstractAction : RishElement<AbstractActionProps, AbstractActionState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                UIState.OnPlayerTargetChanged += OnTarget;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
                SpacetimeService.conn.Db.CharacterStatsState.OnUpdate += OnCharacterStatsUpdate;
                OnTarget();
            }
            void IMountingListener.ElementWillUnmount()
            {
                UIState.OnPlayerTargetChanged -= OnTarget;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
                SpacetimeService.conn.Db.CharacterStatsState.OnUpdate -= OnCharacterStatsUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(InventoryState.GetByOwner(Player.LocalEntityId, 1));
                Setup(CharacterStatsState.Get(Player.LocalEntityId));
                Setup(SkillDesc.Get(Props.skillId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => SimpleContainer.Create(
                className: new ClassName
                {
                    "action-container",
                    "p-2",
                    "text-azure",
                    "pointer-detection"
                },
                context: UIContext.HUD,
                content: HStack.Create(
                    className: "align-items-center",
                    gap: 2,
                    children: new Children
                    {
                        Props.iconSpriteAddress.IsEmpty
                            ? Element.Null
                            : Image.Create(
                                className: new ClassName
                                {
                                    "action-icon-sprite",
                                    Props.iconSize switch
                                    {
                                        IconSize.Wide => "action-icon-wide",
                                        IconSize.Square => "action-icon-square",
                                        IconSize.Slim => "action-icon-slim"
                                    }
                                },
                                spriteAddress: Props.iconSpriteAddress,
                                scaleMode: ScaleMode.ScaleToFit),
                        Props.tier > 0
                            ? TierBadge.Create(tier: Props.tier)
                            : Element.Null,
                        VStack.Create(
                            className: new ClassName {
                                "action-progress-labels",
                                "flex-shrink-0"
                            },
                            gap: 1,
                            children: new Children
                            {
                                Props.name.IsEmpty
                                    ? Element.Null
                                    : H6.Create(
                                        className: new ClassName
                                        {
                                            "text-nowrap",
                                            "text-ellipsis"
                                        },
                                        text: Props.name),
                                Props.action.IsEmpty
                                    ? Element.Null
                                    : P.Create(
                                        className: new ClassName
                                        {
                                            "text-nowrap",
                                            "text-ellipsis"
                                        },
                                        text: Props.action)
                            }),
                        Div.Create(
                            className: new ClassName
                            {
                                "action-progress-bar",
                                "flex-grow-1",
                                "flex-shrink-1"
                            },
                            children: Props.progressBar),
                        !Props.hidePower && State.power > 0
                            ? BadgeLabel.Create(badge: BasicIcons.Damage, label: $"{State.power}")
                            : Element.Null,
                        Props.duration > 0
                            ? SimpleTooltip.Create(
                                text: $"Estimated time left: {{0}}|~{TimeFormat.Medium(Props.estimatedTimeLeft)}",
                                content: BadgeLabel.Create(badge: BasicIcons.Timer, label: TimeFormat.Short(Props.duration, true, false, 2))
                            )
                            : Element.Null,
                        Props.targetEntityId > 0 && Props.skillId > 0
                            ? SmallButton.Create(
                                action: ReTarget,
                                icon: BasicIcons.Focus,
                                disabled: Props.targetEntityId == State.targetEntityId,
                                type: SmallButton.Type.Secondary)
                            : Element.Null
                    }));

            private void ReTarget() => UIState.SetPlayerTarget(Props.targetEntityId);
            private void OnTarget() => SetTargetEntityId(UIState.PlayerTarget);

            private void OnInventoryUpdate(EventContext ctx, InventoryState oldValue, InventoryState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId || newValue.InventoryIndex != 1) return;

                Setup(newValue);
            }

            private void OnCharacterStatsUpdate(EventContext ctx, CharacterStatsState oldValue, CharacterStatsState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                Setup(newValue);
            }

            private void Setup(InventoryState state)
            {
                var toolPower = 0;
                foreach (var pocket in state.Pockets)
                {
                    var stack = pocket.Contents;
                    if (stack == null || stack.Quantity <= 0 || stack.ItemId <= 0 || stack.ItemType != ItemType.Item || !ToolDesc.TryGet(stack.ItemId, out var tool) || tool.ToolType != Props.toolType) continue;
                    toolPower = tool.Power;
                    break;
                }

                SetToolPower(toolPower);
            }

            private void Setup(CharacterStatsState state) => SetSkillPower(Props.SkillType > SkillType.Any ? state?.GetSkillPower(Props.SkillType) ?? 0 : 0);

            private void Setup(SkillDesc skillDesc) => SetSkillIconAddress(skillDesc?.IconAssetName);
        }

        [RishValueType]
        public struct AbstractActionProps
        {
            public RishString iconSpriteAddress;
            public IconSize iconSize;
            public Tier tier;
            public RishString name;
            public RishString action;
            public Element progressBar;
            public int toolType;
            public int skillId;
            public float duration;
            public ulong targetEntityId;
            public float estimatedTimeLeft;
            public bool hidePower;

            public SkillType SkillType => (SkillType)skillId;
        }

        [RishValueType]
        public struct AbstractActionState
        {
            public ulong targetEntityId;
            public int toolPower;
            public float skillPower;
            public RishString skillIconAddress;

            public float power => toolPower + skillPower;
        }
    }
}
