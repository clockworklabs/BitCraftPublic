using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CharacterModal
    {
        public partial class BasicStat : RishElement<BasicStatProps, BasicStatState>, IPropsListener, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.CharacterStatsState.OnUpdate += OnCharacterStatsUpdate;
                SpacetimeService.conn.Db.ActiveBuffState.OnUpdate += OnActiveBuffUpdate;
                SpacetimeService.conn.Db.EquipmentState.OnUpdate += OnEquipmentUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += InventoryState_OnUpdate;
                SpacetimeService.conn.Db.EquipmentPresetState.OnUpdate += EquipmentPresetState_OnUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.CharacterStatsState.OnUpdate -= OnCharacterStatsUpdate;
                SpacetimeService.conn.Db.ActiveBuffState.OnUpdate -= OnActiveBuffUpdate;
                SpacetimeService.conn.Db.EquipmentState.OnUpdate -= OnEquipmentUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= InventoryState_OnUpdate;
                SpacetimeService.conn.Db.EquipmentPresetState.OnUpdate -= EquipmentPresetState_OnUpdate;

            }

            void IPropsListener.PropsDidChange()
            {
                Setup(CharacterStatsState.Get(Props.entityId));
                Setup(ActiveBuffState.Get(Props.entityId));
                Setup(EquipmentState.ActiveEquipmentSlots(Props.entityId, true));
                Setup(InventoryState.GetByOwner(Props.entityId, 1));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => AbstractStat.Create(
                icon: Props.stat.GetIconAddress(),
                title: Props.stat.GetShortTitle(),
                value: State.value + State.inventoryValue,
                format: Props.stat.GetFormat(),
                tooltip: State.artifacts.IsValid || State.effects.IsValid || Props.stat == CharacterStatType.Armor // Eventually all stats will have a static data description, for now, Armor is special
                    ? VStack.Create(
                        className: "character-stat-tooltip",
                        gap: 3,
                        children: new Children
                        {
                            H4.Create(
                                className: new ClassName
                                {
                                    "text-center",
                                    "themed",
                                    "text-azure"
                                },
                                text: Props.stat.GetTitle()
                            ),
                            RTL.Create(size: RTL.Size.S300, details: 2),
                            Props.stat == CharacterStatType.Armor
                                ? new Children
                                {
                                    HStack.Create(
                                        className: new ClassName
                                        {
                                            "align-items-center",
                                            "themed",
                                            "text-azure"
                                        },
                                        gap: 2,
                                        children: new Children
                                        {
                                            P.Create(className: "flex-grow-1", text: "Damage reduction"),
                                            P.Create(className: "text-nowrap", text: $"{(State.value / (State.value + 2000)).Format(StatFormat.TotalPercentage)}")
                                        }),
                                    State.artifacts.IsValid && State.effects.IsValid
                                        ? RTL.Create(size: RTL.Size.S300, details: 4)
                                        : Element.Null
                                }
                                : Element.Null,
                            State.artifacts,
                            State.artifacts.IsValid && State.effects.IsValid
                                ? RTL.Create(size: RTL.Size.S300, details: 4)
                                : Element.Null,
                            State.effects
                        })
                    : Element.Null);

            private void OnCharacterStatsUpdate(EventContext dbEvent, CharacterStatsState oldValue, CharacterStatsState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }
            private void OnActiveBuffUpdate(EventContext ctx, ActiveBuffState oldValue, ActiveBuffState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }
            private void OnEquipmentUpdate(EventContext ctx, EquipmentState oldValue, EquipmentState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                // Cannot use the equipment slots value in case there is an active preset that would override the stats.
                Setup(EquipmentState.ActiveEquipmentSlots(Props.entityId, true));
            }

            private void EquipmentPresetState_OnUpdate(EventContext context, EquipmentPresetState oldRow, EquipmentPresetState newRow)
            {
                // Cannot use the equipment slots value in case there another preset (or none) is active that would override the stats.
                Setup(EquipmentState.ActiveEquipmentSlots(Props.entityId, true));
            }



            private void InventoryState_OnUpdate(EventContext context, InventoryState oldValue, InventoryState newValue)
            {
                if (newValue.OwnerEntityId != Props.entityId || newValue.InventoryIndex != 1) return;

                Setup(newValue);
            }

            private void Setup(CharacterStatsState value) => SetValue(value.GetStat(Props.stat));
            private void Setup(ActiveBuffState state)
            {
                var buffs = state.ActiveBuffs.Where(ab => ActiveBuffState.BuffRemainingTime(ab) != 0 && BuffDesc.TryGet(ab.BuffId, out var desc) && desc.Stats.Any(a => a.Id == Props.stat)).OrderBy(ab => BuffDesc.Get(ab.BuffId).Beneficial);

                using (ManagedContext.New())
                {
                    var effects = new Children();
                    foreach (var desc in buffs)
                    {
                        var buffElement = BasicStatEffect.Create(key: (ulong)desc.BuffId, entityId: Props.entityId,
                            buffId: desc.BuffId);
                        effects.Add(buffElement);
                    }

                    SetEffects(effects.Count > 0
                        ? VStack.Create(
                            gap: 1,
                            children: effects)
                        : Element.Null);
                }
            }
            private void Setup(List<EquipmentSlot> equipmentSlots)
            {
                using (ManagedContext.New())
                {
                    var artifacts = new Children();
                    foreach (var artifactSlotType in EquipmentSlot.AllEquipmentSlots)
                    {
                        var slot = equipmentSlots.FirstOrDefault(equipmentSlot => equipmentSlot.Primary == artifactSlotType);

                        //ignore if no item present
                        if (slot is not { ItemId: > 0 } || !ItemDesc.TryGet(slot.ItemId, out var item))
                        {
                            continue;
                        }

                        //get equipment description
                        var equipmentDesc = EquipmentDesc.Get(slot.ItemId);

                        //only use artifacts that affect stat
                        var modArtifact = equipmentDesc.Stats.FirstOrDefault(a => a.Id == Props.stat);
                        if (modArtifact == null || modArtifact.Value == 0)
                        {
                            continue;
                        }

                        artifacts.Add(HStack.Create(
                            className: new ClassName { "themed", "text-azure", "align-items-center" },
                            gap: 2,
                            children: new Children
                            {
                                P.Create(className: "flex-grow-1", text: item.Name),
                                P.Create(className: "text-nowrap",
                                    text:
                                    $"{{0}}{{1}}|~{(modArtifact.Value > 0 ? "+" : "-")}|~{modArtifact.Value.Format(StatFormat.TotalPercentage)}")
                            }));
                    }

                    SetArtifacts(artifacts.Count > 0
                        ? VStack.Create(
                            gap: 1,
                            children: artifacts)
                        : Element.Null);
                }
            }
            private void Setup(InventoryState state)
            {
                float sum = 0;
                if (!CharacterStatToSkillPower.TryGetValue(Props.stat, out var skill))
                {
                    return;
                }

                foreach (var slot in state.Pockets)
                {
                    //ignore if no item present
                    if (slot.Contents == null || slot.Contents.ItemId <= 0 || !ItemDesc.TryGet(slot.Contents.ItemId, out var item))
                    {
                        continue;
                    }

                    var tools = ToolDesc.Get(slot.Contents.ItemId);
                    var power = tools.Where(d => SkillDesc.Get(ToolTypeDesc.Get(d.ToolType).SkillId)?.SkillType == (int)skill).Select(d => d.Power).Sum();
                    sum += power;
                }

                SetInventoryValue(sum);
            }

            private static readonly Dictionary<CharacterStatType, SkillType> CharacterStatToSkillPower = new Dictionary<CharacterStatType, SkillType>()
            {
                { CharacterStatType.ForestryPower, SkillType.Forestry },
                {CharacterStatType.CarpentryPower, SkillType.Carpentry},
                {CharacterStatType.MasonryPower, SkillType.Masonry},
                {CharacterStatType.MiningPower,SkillType.Mining},
                {CharacterStatType.SmithingPower, SkillType.Smithing},
                {CharacterStatType.ScholarPower, SkillType.Scholar},
                {CharacterStatType.LeatherworkingPower, SkillType.Leatherworking},
                {CharacterStatType.HuntingPower, SkillType.Hunting},
                {CharacterStatType.TailoringPower, SkillType.Tailoring},
                {CharacterStatType.FarmingPower, SkillType.Farming},
                {CharacterStatType.FishingPower, SkillType.Fishing},
                {CharacterStatType.CookingPower, SkillType.Cooking},
                {CharacterStatType.ForagingPower, SkillType.Foraging },
            };
        }

        [RishValueType]
        public struct BasicStatProps
        {
            public ulong entityId;
            public CharacterStatType stat;
        }

        [RishValueType]
        public struct BasicStatState
        {
            public float value;
            public float inventoryValue;

            public Element artifacts;
            public Element effects;
        }
    }
}