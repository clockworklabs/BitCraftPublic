using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EntityStats : RishElement<EntityStatsProps>
    {
        protected override Element Render()
        {
            var children = new Children();
            foreach (var stat in Props.stats)
            {
                if (stat.IsEmpty)
                {
                    continue;
                }

                children.Add(HStack.Create(children: new Children
                {
                    BadgeLabel.Create(badge: stat.icon, label: stat.name),
                    P.Create(
                        className: new ClassName
                        {
                            "text-right",
                            "flex-grow-1"
                        },
                        text: stat.value,
                        enableRichText: true)
                }));
            }

            return VStack.Create(gap: 1, children: children);
        }
    }

    public struct EntityStat
    {
        public RishString icon;
        public RishString name;
        public RishString value;

        public bool IsEmpty => icon.IsEmpty && name.IsEmpty && value.IsEmpty;

        public static EntityStat Health(int value, int? comparisonValue = null)
        {
            string comparison;
            if (comparisonValue.HasValue)
            {
                var diff = value - comparisonValue.Value;
                var positive = diff >= 0;
                comparison = $"<style={{0}}>{{1}}{{2}}|~{(positive ? "green" : "red")}|~{(positive ? "+" : "-")}|~{diff}";
            }
            else
            {
                comparison = null;
            }

            return new EntityStat
            {
                icon = BasicIcons.Health,
                name = "Health",
                value = $"{{0}}{{1}}</style>|~{comparison}|~{value}"
            };
        }

        public static EntityStat Stamina(int value, int? comparisonValue = null)
        {
            string comparison;
            if (comparisonValue.HasValue)
            {
                var diff = value - comparisonValue.Value;
                var positive = diff >= 0;
                comparison = $"<style={{0}}>{{1}}{{2}}|~{(positive ? "green" : "red")}|~{(positive ? "+" : "-")}|~{diff}";
            }
            else
            {
                comparison = null;
            }

            return new EntityStat
            {
                icon = BasicIcons.Stamina,
                name = "Stamina",
                value = $"{{0}}{{1}}</style>|~{comparison}|~{value}"
            };
        }

        public static EntityStat Satiation(int value, int? comparisonValue = null)
        {
            string comparison;
            if (comparisonValue.HasValue)
            {
                var diff = value - comparisonValue.Value;
                var positive = diff >= 0;
                comparison = $"<style={{0}}>{{1}}{{2}}|~{(positive ? "red" : "green")}|~{(positive ? "+" : "-")}|~{diff}";
            }
            else
            {
                comparison = null;
            }

            return new EntityStat
            {
                icon = BasicIcons.SmallStomach,
                name = "Satiation",
                value = $"{{0}}{{1}}</style>|~{comparison}|~{value}"
            };
        }

        public static EntityStat WeaponDamage(string weaponType, int minDamage, int maxDamage) => Damage($"{{0}} Damage|~{weaponType}", minDamage, maxDamage);
        public static EntityStat Damage(int minDamage, int maxDamage) => Damage($"Damage", minDamage, maxDamage);
        public static EntityStat Damage(string name, int minDamage, int maxDamage) => new()
        {
            icon = BasicIcons.CrossSwords,
            name = name,
            value = minDamage == maxDamage ? $"{minDamage}" : $"{{0}} - {{1}}|~{minDamage}|~{maxDamage}"
        };

        public static EntityStat WeaponCooldownMultiplier(float multiplier)
        {
            return new EntityStat
            {
                icon = BasicIcons.Timer,
                name = "Cooldown Multiplier",
                value = $"{{0}}x|~{multiplier}"
            };
        }

        public static EntityStat WeaponStaminaMultiplier(float multiplier)
        {
            return new EntityStat
            {
                icon = BasicIcons.Stamina,
                name = "Stamina Drain",
                value = $"{{0}}x|~{multiplier}"
            };
        }

        public static EntityStat ToolPower(int value, int toolTypeId, string toolTypeName)
        {
            var toolTypeStr = (toolTypeId == 14) ? "Construction" : toolTypeName.ToString();

            var icon = BasicIcons.Axe;
            switch (toolTypeId)
            {
                case 1:
                    icon = BasicIcons.Axe;
                    break;
                case 4:
                    icon = BasicIcons.Pickaxe;
                    break;
                case 12:
                    icon = BasicIcons.Scythe;
                    break;
                case 14:
                    icon = BasicIcons.Shovel;
                    break;
                default:
                    break;
            }

            return new EntityStat
            {
                icon = icon,
                name = $"{{0}} Power|~{toolTypeStr}",
                value = $"{value}"
            };
        }

        public static EntityStat MaxHealth(CharacterStatType id, int value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}|~{sign}|~{value}"
            };
        }

        public static EntityStat MaxStamina(CharacterStatType id, int value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}|~{sign}|~{value}"
            };
        }

        public static EntityStat PassiveHealthRegenRate(CharacterStatType id, float value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}/s|~{sign}|~{value}"
            };
        }

        public static EntityStat PassiveStaminaRegenRate(CharacterStatType id, float value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}/s|~{sign}|~{value}"
            };
        }

        public static EntityStat MovementMultiplier(CharacterStatType id, float value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}%|~{sign}|~{value * 100}"
            };
        }

        public static EntityStat SprintMultiplier(CharacterStatType id, float value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}%|~{sign}|~{value * 100}"
            };
        }

        public static EntityStat SprintStaminaDrain(CharacterStatType id, float value)
        {
            var sign = (value < 0) ? "+" : "-";
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}|~{sign}|~{value}"
            };
        }

        public static EntityStat Armor(CharacterStatType id, int value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}|~{sign}|~{value}"
            };
        }

        public static EntityStat Evasion(CharacterStatType id, int value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}|~{sign}|~{value}"
            };
        }

        public static EntityStat Accuracy(CharacterStatType id, int value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}|~{sign}|~{value}"
            };
        }

        public static EntityStat WeaponStrengthMultiplier(float value) => new()
        {
            icon = CharacterStatType.Strength.GetIconAddress(),
            name = "Strength",
            value = $"{{0}}x|~{value}"
        };

        public static EntityStat WeaponAccuracyMultiplier(float value) => new()
        {
            icon = CharacterStatType.Accuracy.GetIconAddress(),
            name = "Accuracy",
            value = $"{{0}}x|~{value}"
        };

        public static EntityStat Cooldown(float value) => new EntityStat
        {
            icon = CharacterStatType.CooldownMultiplier.GetIconAddress(),
            name = "Cooldown",
            value = TimeFormat.Numeric(value)
        };
        public static EntityStat GlobalCooldown(float value) => new EntityStat
        {
            icon = CharacterStatType.CooldownMultiplier.GetIconAddress(),
            name = "Global Cooldown",
            value = TimeFormat.Numeric(value)
        };

        public static EntityStat CooldownMultiplier(CharacterStatType id, float value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}%|~{sign}|~{value * 100}"
            };
        }

        public static EntityStat HuntingWeaponPower(CharacterStatType id, int value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}|~{sign}|~{value}"
            };
        }

        public static EntityStat Strength(int value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = CharacterStatType.Strength.GetIconAddress(),
                name = "Strength",
                value = $"{{0}}{{1}}|~{sign}|~{value}"
            };
        }

        public static EntityStat ColdProtection(CharacterStatType id, int value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}|~{sign}|~{value}"
            };
        }

        public static EntityStat HeatProtection(CharacterStatType id, int value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}|~{sign}|~{value}"
            };
        }

        public static EntityStat DodgeChance(CharacterStatType id, float value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}%|~{sign}|~{value}"
            };
        }

        public static EntityStat CraftingSpeed(CharacterStatType id, float value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}%|~{sign}|~{value * 100}"
            };
        }

        public static EntityStat GatheringSpeed(CharacterStatType id, float value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}%|~{sign}|~{value * 100}"
            };
        }

        public static EntityStat BuildingSpeed(CharacterStatType id, float value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}%|~{sign}|~{value * 100}"
            };
        }

        public static EntityStat HungerRegenRate(CharacterStatType id, float value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}/s|~{sign}|~{value}"
            };
        }

        public static EntityStat MaxHunger(CharacterStatType id, int value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}|~{sign}|~{value}"
            };
        }

        public static EntityStat StackCapacity(int value)
        {
            return new EntityStat
            {
                icon = BasicIcons.Stack,
                name = "Stack Capacity",
                value = $"{value}"
            };
        }

        public static EntityStat ToolRequirement(int toolType, int tier)
        {
            if (!ToolTypeDesc.TryGet(toolType, out var toolTypeDesc))
            {
                return default;
            }

            return new EntityStat
            {
                icon = BasicIcons.Tool,
                name = "Required Tool",
                value = $"Tier {{0}} {{1}}|~{tier}|~{toolTypeDesc.Name}"
            };
        }

        public static EntityStat ActionsRequirement(int value) => value <= 0 ? default : new EntityStat
        {
            icon = BasicIcons.Stamina,
            name = "Actions",
            value = $"{value}"
        };

        public static EntityStat LevelRequirement(int skillId, int level)
        {
            if (level <= 0 || !SkillDesc.TryGet(skillId, out var skill))
            {
                return default;
            }

            return new EntityStat { icon = skill.IconAssetName, name = skill.Name, value = $"Level {{0}}|~{level}" };
        }

        public static EntityStat KnowledgeRequirement(string knowledge)
        {
            return new EntityStat
            {
                icon = BasicIcons.Tool,
                name = "Knowledge",
                value = $"{knowledge}"
            };
        }

        public static EntityStat InteriorRequirement(int value) => value <= 0 ? default : new EntityStat
        {
            icon = BasicIcons.Placeholder,
            name = "Interior",
            value = $"Tier {{0}}|~{value}"
        };

        public static EntityStat PavingRequirement(int value) => value <= 0 ? default : new EntityStat
        {
            icon = BasicIcons.Placeholder,
            name = "Paving",
            value = $"Tier {{0}}|~{value}"
        };

        public static EntityStat ClaimTechRequirement(int techId)
        {
            if (techId <= 0 || !ClaimTechDesc.TryGet(techId, out var tech))
            {
                return default;
            }

            return new EntityStat
            {
                icon = BasicIcons.Placeholder,
                name = "Claim Tech",
                value = tech.Name
            };
        }

        public static EntityStat TimeRequirement(float value) => value <= 0 ? default : new EntityStat
        {
            icon = BasicIcons.Placeholder,
            name = "Time",
            value = TimeFormat.Numeric(value)
        };

        public static EntityStat StaminaRequirement(int value) => value <= 0 ? default : new EntityStat
        {
            icon = BasicIcons.Stamina,
            name = "Stamina",
            value = $"{value}"
        };

        public static EntityStat HealthRequirement(int value) => value <= 0 ? default : new EntityStat
        {
            icon = BasicIcons.Health,
            name = "Health",
            value = $"{value}"
        };

        public static EntityStat EnemySpeed(int value) => value <= 0 ? default : new EntityStat
        {
            icon = BasicIcons.Sprint,
            name = "Speed",
            value = $"{value}"
        };

        public static EntityStat ActiveHealthRegenRate(CharacterStatType id, float value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}/s|~{sign}|~{value}"
            };
        }

        public static EntityStat ActiveStaminaRegenRate(CharacterStatType id, float value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}/s|~{sign}|~{value}"
            };
        }

        public static EntityStat ClimbProficiency(CharacterStatType id, float value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}|~{sign}|~{value}"
            };
        }

        public static EntityStat Range(float value) => new EntityStat
        {
            icon = BasicIcons.Range,
            name = "Range",
            value = $"{value}"
        };

        public static EntityStat FromGenericStatsString(CharacterStatType id, string description)
        {
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = description
            };
        }

        public static EntityStat FromGenericStatsPercentage(CharacterStatType id, float value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}%|~{sign}|~{value * 100}"
            };
        }

        public static EntityStat FromGenericStatsFloat(CharacterStatType id, float value)
        {
            var sign = value > 0 ? "+" : string.Empty;
            return new EntityStat
            {
                icon = id.GetIconAddress(),
                name = id.GetTitle(),
                value = $"{{0}}{{1}}|~{sign}|~{value}"
            };
        }

        private static EntityStat AbsolutePercentage(CharacterStatType id, float value) => new()
        {
            icon = id.GetIconAddress(),
            name = id.GetTitle(),
            value = $"{{0}}%|~{value * 100}"
        };

        public static EntityStat FromString(string message)
        {
            return new EntityStat
            {
                name = message
            };
        }

        public static EntityStat FromCsvStatEntry(CsvStatEntry stat)
        {
            switch (stat.Id)
            {
                case CharacterStatType.MaxHealth:
                    return MaxHealth(stat.Id, (int)stat.Value);
                case CharacterStatType.MaxStamina:
                    return MaxStamina(stat.Id, (int)stat.Value);
                case CharacterStatType.PassiveHealthRegenRate:
                    return PassiveHealthRegenRate(stat.Id, stat.Value);
                case CharacterStatType.ActiveHealthRegenRate:
                    return ActiveHealthRegenRate(stat.Id, stat.Value);
                case CharacterStatType.PassiveStaminaRegenRate:
                    return PassiveStaminaRegenRate(stat.Id, stat.Value);
                case CharacterStatType.ActiveStaminaRegenRate:
                    return ActiveStaminaRegenRate(stat.Id, stat.Value);
                case CharacterStatType.MovementMultiplier:
                case CharacterStatType.CartSpeed:
                case CharacterStatType.MountSpeed:
                case CharacterStatType.BoatSpeed:
                    return MovementMultiplier(stat.Id, stat.Value);
                case CharacterStatType.SprintMultiplier:
                    return SprintMultiplier(stat.Id, 0);
                case CharacterStatType.SprintStaminaDrain:
                    return SprintStaminaDrain(stat.Id, 0);
                case CharacterStatType.Armor:
                    return Armor(stat.Id, (int)stat.Value);
                case CharacterStatType.CooldownMultiplier:
                    return CooldownMultiplier(stat.Id, stat.Value);
                case CharacterStatType.HuntingWeaponPower:
                    return HuntingWeaponPower(stat.Id, (int)stat.Value);
                case CharacterStatType.Strength:
                    return Strength((int)stat.Value);
                case CharacterStatType.Evasion:
                    return Evasion(stat.Id, (int)stat.Value);
                case CharacterStatType.Accuracy:
                    return Accuracy(stat.Id, (int)stat.Value);
                case CharacterStatType.ColdProtection:
                    return ColdProtection(stat.Id, (int)stat.Value);
                case CharacterStatType.HeatProtection:
                    return HeatProtection(stat.Id, (int)stat.Value);
                case CharacterStatType.CraftingSpeed:
                    return CraftingSpeed(stat.Id, stat.Value);
                case CharacterStatType.GatheringSpeed:
                    return GatheringSpeed(stat.Id, stat.Value);
                case CharacterStatType.BuildingSpeed:
                    return BuildingSpeed(stat.Id, stat.Value);
                case CharacterStatType.SatiationRegenRate:
                    return HungerRegenRate(stat.Id, stat.Value);
                case CharacterStatType.MaxSatiation:
                    return MaxHunger(stat.Id, (int)stat.Value);
                case CharacterStatType.ClimbProficiency:
                    return ClimbProficiency(stat.Id, stat.Value);
                case CharacterStatType.ToolbeltSlots:
                    return FromGenericStatsString(stat.Id, $"{{0}}{{1}} Slots|~{ToSign(stat.Value)}|~{stat.Value}");
                case CharacterStatType.DefenseLevel:
                    return FromGenericStatsString(stat.Id, $"{{0}}{{1}} Level|~{ToSign(stat.Value)}|~{stat.Value}");
                case CharacterStatType.ForestrySpeed:
                    return FromGenericStatsPercentage(stat.Id, stat.Value);
                case CharacterStatType.CarpentrySpeed:
                    return FromGenericStatsPercentage(stat.Id, stat.Value);
                case CharacterStatType.MasonrySpeed:
                    return FromGenericStatsPercentage(stat.Id, stat.Value);
                case CharacterStatType.MiningSpeed:
                    return FromGenericStatsPercentage(stat.Id, stat.Value);
                case CharacterStatType.SmithingSpeed:
                    return FromGenericStatsPercentage(stat.Id, stat.Value);
                case CharacterStatType.ScholarSpeed:
                    return FromGenericStatsPercentage(stat.Id, stat.Value);
                case CharacterStatType.LeatherworkingSpeed:
                    return FromGenericStatsPercentage(stat.Id, stat.Value);
                case CharacterStatType.HuntingSpeed:
                    return FromGenericStatsPercentage(stat.Id, stat.Value);
                case CharacterStatType.TailoringSpeed:
                    return FromGenericStatsPercentage(stat.Id, stat.Value);
                case CharacterStatType.FarmingSpeed:
                    return FromGenericStatsPercentage(stat.Id, stat.Value);
                case CharacterStatType.FishingSpeed:
                    return FromGenericStatsPercentage(stat.Id, stat.Value);
                case CharacterStatType.CookingSpeed:
                    return FromGenericStatsPercentage(stat.Id, stat.Value);
                case CharacterStatType.ForagingSpeed:
                    return FromGenericStatsPercentage(stat.Id, stat.Value);
                case CharacterStatType.ForestryPower:
                    return FromGenericStatsFloat(stat.Id, stat.Value);
                case CharacterStatType.CarpentryPower:
                    return FromGenericStatsFloat(stat.Id, stat.Value);
                case CharacterStatType.MasonryPower:
                    return FromGenericStatsFloat(stat.Id, stat.Value);
                case CharacterStatType.MiningPower:
                    return FromGenericStatsFloat(stat.Id, stat.Value);
                case CharacterStatType.SmithingPower:
                    return FromGenericStatsFloat(stat.Id, stat.Value);
                case CharacterStatType.ScholarPower:
                    return FromGenericStatsFloat(stat.Id, stat.Value);
                case CharacterStatType.LeatherworkingPower:
                    return FromGenericStatsFloat(stat.Id, stat.Value);
                case CharacterStatType.HuntingPower:
                    return FromGenericStatsFloat(stat.Id, stat.Value);
                case CharacterStatType.TailoringPower:
                    return FromGenericStatsFloat(stat.Id, stat.Value);
                case CharacterStatType.FarmingPower:
                    return FromGenericStatsFloat(stat.Id, stat.Value);
                case CharacterStatType.FishingPower:
                    return FromGenericStatsFloat(stat.Id, stat.Value);
                case CharacterStatType.CookingPower:
                    return FromGenericStatsFloat(stat.Id, stat.Value);
                case CharacterStatType.ForagingPower:
                    return FromGenericStatsFloat(stat.Id, stat.Value);
                case CharacterStatType.ExperienceRate:
                    return FromGenericStatsPercentage(stat.Id, stat.Value);
                case CharacterStatType.CarpentryCritChance or
                    CharacterStatType.FarmingCritChance or
                    CharacterStatType.FishingCritChance or
                    CharacterStatType.ForagingCritChance or
                    CharacterStatType.ForestryCritChance or
                    CharacterStatType.HexiteGatheringCritChance or
                    CharacterStatType.HuntingCritChance or
                    CharacterStatType.LeatherworkingCritChance or
                    CharacterStatType.MasonryCritChance or
                    CharacterStatType.MiningCritChance or
                    CharacterStatType.ScholarCritChance or
                    CharacterStatType.SmithingCritChance or
                    CharacterStatType.TailoringCritChance:
                    return AbsolutePercentage(stat.Id, stat.Value);
                default:
#if UNITY_EDITOR
                    UnityEngine.Debug.LogWarning($"[Editor Only Warning] ItemInfo.Render() : the switch statement to add stats does not explicitly handle {stat.Id.ToString()}. To avoid missing stat descriptions, we should handle every case in the code.");
#endif
                    // Use this generic case as the best guess

                    return stat.IsPct
                        ? FromGenericStatsPercentage(stat.Id, stat.Value)
                        : FromGenericStatsFloat(stat.Id, stat.Value);
            }
        }

        private static string ToSign(float value)
        {
            // If value is negative, value.ToString() will automatically add "-" so we can just return an empty string.
            var sign = value > 0 ? "+" : string.Empty;
            return sign;
        }
    }

    [RishValueType]
    public struct EntityStatsProps
    {
        public RishList<EntityStat> stats;
    }
}