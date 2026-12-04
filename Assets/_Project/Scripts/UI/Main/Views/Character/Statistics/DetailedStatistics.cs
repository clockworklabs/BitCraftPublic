using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CharacterModal
    {
        public partial class DetailedStatistics : RishElement<DetailedStatisticsProps>
        {
            protected override Element Render()
            {
                var professionsStats = new RishList<StatisticsGroupDetails>();
                foreach (var skillId in SkillDesc.ProfessionalSkillIds)
                {
                    professionsStats.Add(ProfessionStats(skillId));
                }

                return VStack.Create(
                    className: new ClassName
                    {
                        "flex-grow-1",
                        "themed",
                        "bg-paper"
                    },
                    gap: 5,
                    children: new Children
                    {
                        HStack.Create(
                            className: "align-items-center",
                            gap: 3,
                            children: new Children
                            {
                                SmallButton.Create(action: GoBack, icon: BasicIcons.ChevronLeft),
                                H4.Create(text: "Detailed Stats")
                            }),
                        VScrollView.Create(
                            className: "flex-grow-1",
                            gap: 5,
                            children: new Children
                            {
                                StatisticsSection.Create(
                                    entityId: Props.entityId,
                                    title: "Character",
                                    columnsCount: 2,
                                    groups: new RishList<StatisticsGroupDetails>
                                    {
                                        BaseStats(),
                                        RegenStats(),
                                        CombatStats(),
                                        AllProfessionsStats(),
                                        EnvironmentStats()
                                    }),
                                StatisticsSection.Create(
                                    entityId: Props.entityId,
                                    title: "Professions",
                                    columnsCount: 4,
                                    groups: professionsStats)
                            })
                    });
            }

            private void GoBack() => Props.backAction?.Invoke();

            [RequiresManagedContext]
            private static StatisticsGroupDetails BaseStats() => new()
            {
                title = "Base",
                stats = new RishList<StatDefinition>
                {
                    StatDefinition.From(CharacterStatType.MaxHealth),
                    StatDefinition.From(CharacterStatType.MaxStamina),
                    StatDefinition.From(CharacterStatType.MaxSatiation),
                    StatDefinition.From(CharacterStatType.MovementMultiplier),
                    StatDefinition.From(CharacterStatType.CartSpeed),
                    StatDefinition.From(CharacterStatType.MountSpeed),
                    StatDefinition.From(CharacterStatType.BoatSpeed),
                    //StatDefinition.From(CharacterStatType.SprintMultiplier),
                    //StatDefinition.From(CharacterStatType.SprintStaminaDrain)
                }
            };
            [RequiresManagedContext]
            private static StatisticsGroupDetails RegenStats() => new()
            {
                title = "Regen",
                stats = new RishList<StatDefinition>
                {
                    StatDefinition.From(CharacterStatType.PassiveHealthRegenRate),
                    StatDefinition.From(CharacterStatType.ActiveHealthRegenRate),
                    new()
                    {
                        icon = BasicIcons.Health,
                        title = "Total Health Regen",
                        format = CharacterStatType.PassiveHealthRegenRate.GetFormat(),
                        stats = new RishList<CharacterStatType>
                        {
                            CharacterStatType.PassiveHealthRegenRate,
                            CharacterStatType.ActiveHealthRegenRate
                        },
                        operation = CombinedStat.Operation.Addition
                    },
                    StatDefinition.From(CharacterStatType.PassiveStaminaRegenRate),
                    StatDefinition.From(CharacterStatType.ActiveStaminaRegenRate),
                    new()
                    {
                        icon = BasicIcons.Stamina,
                        title = "Total Stamina Regen",
                        format = CharacterStatType.PassiveStaminaRegenRate.GetFormat(),
                        stats = new RishList<CharacterStatType>
                        {
                            CharacterStatType.PassiveStaminaRegenRate,
                            CharacterStatType.ActiveStaminaRegenRate
                        },
                        operation = CombinedStat.Operation.Addition
                    }
                }
            };
            [RequiresManagedContext]
            private static StatisticsGroupDetails CombatStats() => new()
            {
                title = "Combat",
                stats = new RishList<StatDefinition>
                {
                    StatDefinition.From(CharacterStatType.Armor),
                    StatDefinition.From(CharacterStatType.Accuracy),
                    StatDefinition.From(CharacterStatType.Evasion),
                    StatDefinition.From(CharacterStatType.Strength),
                    StatDefinition.From(CharacterStatType.HuntingWeaponPower),
                    StatDefinition.From(CharacterStatType.CooldownMultiplier)
                }
            };
            [RequiresManagedContext]
            private static StatisticsGroupDetails AllProfessionsStats() => new()
            {
                title = "All Professions",
                stats = new RishList<StatDefinition>
                {
                    StatDefinition.From(CharacterStatType.GatheringSpeed),
                    StatDefinition.From(CharacterStatType.CraftingSpeed),
                    StatDefinition.From(CharacterStatType.BuildingSpeed)
                }
            };
            [RequiresManagedContext]
            private static StatisticsGroupDetails EnvironmentStats() => new()
            {
                title = "Environment",
                stats = new RishList<StatDefinition>
                {
                    StatDefinition.From(CharacterStatType.HeatProtection),
                    StatDefinition.From(CharacterStatType.ColdProtection)
                }
            };

            [RequiresManagedContext]
            private static StatisticsGroupDetails ProfessionStats(int id)
            {
                var desc = SkillDesc.Get(id);
                var type = (SkillType)id;

                return new StatisticsGroupDetails
                {
                    title = desc.Title,
                    stats = new RishList<StatDefinition>
                    {
                        StatDefinition.From(type.GetPowerStat()),
                        StatDefinition.From(type.GetSpeedStat()),
                        StatDefinition.From(type.GetCritChanceStat()),
                        StatDefinition.From(type.GetCritMultiplierStat())
                    }
                };
            }
        }

        [RishValueType]
        public struct DetailedStatisticsProps
        {
            public ulong entityId;

            [IgnoreComparison]
            public Action backAction;
        }
    }
}