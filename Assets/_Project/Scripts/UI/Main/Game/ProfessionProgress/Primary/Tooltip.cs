using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class PrimaryProfession
    {
        public partial class Tooltip : RishElement<TooltipProps, TooltipState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ExperienceState.OnUpdate += OnExperienceUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
                SpacetimeService.conn.Db.CharacterStatsState.OnUpdate += OnStatsUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ExperienceState.OnUpdate -= OnExperienceUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
                SpacetimeService.conn.Db.CharacterStatsState.OnUpdate += OnStatsUpdate;
            }

            void IPropsListener.PropsDidChange() => InitialSetup();
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (!SkillDesc.TryGet(Props.id, out var desc))
                {
                    return Element.Null;
                }

                return VStack.Create(
                    className: "text-center",
                    gap: 3,
                    children: new Children
                    {
                        Icon.Create(
                            className: "align-self-center",
                            size: 6,
                            symbol: desc.IconAssetName),
                        H5.Create(text: desc.Name),
                        H6.Create(text: $"Level {{0}}|~{State.level}"),
                        RTL.Create(
                            className: new ClassName
                            {
                                "themed",
                                "tint-wine--20"
                            },
                            customColor: true,
                            size: RTL.Size.S400,
                            details: 2),
                        P.Create(text: $"{{0}} EXP to Level {{1}}|~{State.nextTargetExperience - State.currentExperience}|~{State.level + 1}"),
                        ProgressBar.Create(
                            value: State.progress,
                            label: $"{{0}} / {{1}}|~{State.currentExperience}|~{State.nextTargetExperience}",
                            color: ProgressBar.Color.Blue),
                        RTL.Create(
                            className: new ClassName
                            {
                                "themed",
                                "tint-wine--20"
                            },
                            customColor: true,
                            size: RTL.Size.S400,
                            details: 4),
                        VStack.Create(
                            gap: 1,
                            children: new Children
                            {
                                CharacterModal.AbstractStat.Create(
                                    icon: BasicIcons.Damage,
                                    title: "Total Power",
                                    value: State.toolPower.HasValue ? State.toolPower.Value + State.skillPower : 0,
                                    format: StatFormat.TotalInteger),
                                CharacterModal.AbstractStat.Create(
                                    icon: BasicIcons.Store,
                                    title: "Total Gathering Speed",
                                    value: State.skillSpeed + State.gatheringSpeed - 1f,
                                    format: StatFormat.TotalPercentage),
                                CharacterModal.AbstractStat.Create(
                                    icon: BasicIcons.Tool,
                                    title: "Total Crafting Speed",
                                    value: State.skillSpeed + State.craftingSpeed - 1f,
                                    format: StatFormat.TotalPercentage)
                            })
                    });
            }

            private void OnExperienceUpdate(EventContext dbEvent, ExperienceState oldValue, ExperienceState newValue)
            {
                if (newValue.EntityId != Props.entityId)
                {
                    return;
                }

                Setup(newValue.ExperienceStacks.FirstOrDefault(a => a.SkillId == Props.id));
            }

            private void OnInventoryUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
            {
                if (newValue.EntityId != State.inventoryEntityId)
                {
                    return;
                }

                Setup(newValue);
            }

            private void OnStatsUpdate(EventContext dbEvent, CharacterStatsState oldValue, CharacterStatsState newValue)
            {
                if (newValue.EntityId != Props.entityId)
                {
                    return;
                }

                Setup(newValue);
            }

            private void InitialSetup()
            {
                SetInventoryEntityId(InventoryState.GetByOwner(Props.entityId, 1)?.EntityId ?? 0);

                var toolType = SpacetimeService.conn.Db.ToolTypeDesc.SkillId.Find(Props.id)?.Id ?? 0;
                SetToolIndex(toolType - 1);

                Setup(ExperienceState.Get(Props.entityId).ExperienceStacks.FirstOrDefault(a => a.SkillId == Props.id));
                Setup(InventoryState.Get(State.inventoryEntityId));
                Setup(SpacetimeService.conn.Db.CharacterStatsState.EntityId.Find(Props.entityId));
            }

            private void Setup(ExperienceStack stack)
            {
                SetLevel(stack?.Level ?? 0);
                SetCurrentExperience(stack?.CurrentExperience ?? 0);
                SetNextTargetExperience(stack?.NextTarget ?? 0);
                SetProgress(stack?.CurrentLevelProgress ?? 0);
            }

            private void Setup(InventoryState stack)
            {
                var contents = stack?.GetPocketContents(State.toolIndex);
                if (contents is not { Quantity: > 0 } || !ToolDesc.TryGet(contents.ItemId, out var toolDesc))
                {
                    SetToolPower(null);
                }
                else
                {
                    SetToolPower(toolDesc.Power);
                }
            }

            private void Setup(CharacterStatsState value)
            {
                var type = (SkillType)Props.id;

                SetSkillPower(value.GetStat(type.GetPowerStat()));
                SetSkillSpeed(value.GetStat(type.GetSpeedStat()));

                SetGatheringSpeed(value.GetStat(CharacterStatType.GatheringSpeed));
                SetCraftingSpeed(value.GetStat(CharacterStatType.CraftingSpeed));
            }
        }

        [RishValueType]
        public struct TooltipProps
        {
            public ulong entityId;
            public int id;
        }

        [RishValueType]
        public struct TooltipState
        {
            public int level;
            public int currentExperience;
            public int nextTargetExperience;
            public float progress;
            public ulong inventoryEntityId;
            public int toolIndex;
            public float? toolPower;
            public float skillPower;
            public float skillSpeed;
            public float gatheringSpeed;
            public float craftingSpeed;
        }
    }
}