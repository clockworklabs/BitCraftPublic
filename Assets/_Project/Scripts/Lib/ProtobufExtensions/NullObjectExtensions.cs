using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class ItemDesc
    {
        public bool IsNull()
        {
            return Id == -1;
        }

        public static ItemDesc Null => NewEmpty(-1);

        public static ItemDesc NewEmpty(int id) => new ItemDesc
        {
            Id = id,
            Name = "",
            Description = "",
            Volume = 0,
            ModelAssetName = "Items/ItemName",
            IconAssetName = "Items/ItemName",
        };
    }

    public partial class ItemStack
    {
        public static bool IsNullOrEmpty(ItemStack itemStack)
        {
            return (itemStack.ItemId == -1) || (itemStack.Quantity == 0);
        }

        public static ItemStack Null => new ItemStack
        {
            ItemId = -1,
            Quantity = 0,
            ItemType = ItemType.Item,
        };
    }

    public partial class InputItemStack
    {
        public static bool IsNullOrEmpty(InputItemStack itemStack)
        {
            return (itemStack.ItemId == -1) || (itemStack.Quantity == 0);
        }

        public static InputItemStack Null => new InputItemStack
        {
            ItemId = -1,
            Quantity = 0
        };
    }


    public partial class CraftingRecipeDesc
    {
        public static CraftingRecipeDesc NewEmpty(int id)
        {
            CraftingRecipeDesc recipe = new CraftingRecipeDesc
            {
                Id = id,
                Name = "",
                StaminaRequirement = 0,
                TimeRequirement = 1,
            };
            recipe.CraftedItemStacks.Add(ItemStack.Null);
            recipe.ConsumedItemStacks.Add(InputItemStack.Null);
            recipe.ConsumedItemStacks.Add(InputItemStack.Null);
            recipe.ConsumedItemStacks.Add(InputItemStack.Null);
            recipe.BuildingRequirement = BuildingRequirement.Null;
            recipe.ToolRequirements.Add(ToolRequirement.Null);
            recipe.LevelRequirements.Add(LevelRequirement.Null);
            recipe.ExperiencePerProgress.Add(ExperienceStackF32.Null);
            return recipe;
        }
    }

    public partial class ExtractionRecipeDesc
    {
        public static ExtractionRecipeDesc NewEmpty(int id)
        {
            ExtractionRecipeDesc recipe = new ExtractionRecipeDesc
            {
                Id = id,
                VerbPhrase = "",
                StaminaRequirement = 0,
                TimeRequirement = 1,
            };
            recipe.ExtractedItemStacks.Add(new ProbabilisticItemStack() { ItemStack = ItemStack.Null });
            recipe.ConsumedItemStacks.Add(InputItemStack.Null);
            recipe.ToolRequirements.Add(ToolRequirement.Null);
            recipe.LevelRequirements.Add(LevelRequirement.Null);
            recipe.ExperiencePerProgress.Add(ExperienceStackF32.Null);
            return recipe;
        }
    }

    public partial class ConstructionRecipeDesc
    {
        public static ConstructionRecipeDesc NewEmpty(int id)
        {
            ConstructionRecipeDesc recipe = new ConstructionRecipeDesc
            {
                Id = id,
                Name = "",
                BuildingDescriptionId = -1,
                StaminaRequirement = 0,
                TimeRequirement = 1,
                ConsumedBuilding = -1,
            };
            recipe.ConsumedItemStacks.Add(InputItemStack.Null);
            recipe.ConsumedItemStacks.Add(InputItemStack.Null);
            recipe.ConsumedItemStacks.Add(InputItemStack.Null);
            recipe.ConsumedItemStacks.Add(InputItemStack.Null);
            recipe.ToolRequirements.Add(ToolRequirement.Null);
            recipe.LevelRequirements.Add(LevelRequirement.Null);
            recipe.ExperiencePerProgress.Add(ExperienceStackF32.Null);
            return recipe;
        }
    }

    public partial class DeconstructionRecipeDesc
    {
        public static DeconstructionRecipeDesc NewEmpty(int id)
        {
            DeconstructionRecipeDesc recipe = new DeconstructionRecipeDesc
            {
                Id = id,
                TimeRequirement = 1,
                ConsumedBuilding = -1,
            };
            recipe.OutputItemStacks.Add(ItemStack.Null);
            recipe.OutputItemStacks.Add(ItemStack.Null);
            recipe.OutputItemStacks.Add(ItemStack.Null);
            recipe.OutputItemStacks.Add(ItemStack.Null);
            recipe.ToolRequirements.Add(ToolRequirement.Null);
            recipe.LevelRequirements.Add(LevelRequirement.Null);
            recipe.ExperiencePerProgress.Add(ExperienceStackF32.Null);
            return recipe;
        }
    }

    public partial class DeployableDesc
    {
        public static bool IsNull(DeployableDesc deployable)
        {
            return deployable.Id == -1;
        }

        public static DeployableDesc Null => NewEmpty(ItemDesc.Null.Id);

        public static DeployableDesc NewEmpty(int id) => new DeployableDesc
        {
            Id = id,
            Capacity = 1,
            Speed = new System.Collections.Generic.List<MovementSpeed>(),
        };
    }

    public partial class WeaponDesc
    {
        public static bool IsNull(WeaponDesc weapon)
        {
            return weapon.ItemId == -1;
        }

        public static WeaponDesc Null => NewEmpty(ItemDesc.Null.Id);

        public static WeaponDesc NewEmpty(int id) => new WeaponDesc
        {
            ItemId = id,
            WeaponType = -1,
            MinDamage = 0,
            MaxDamage = 0,
            Cooldown = 1,
            StaminaUseMultiplier = 1,
        };
    }

    public partial class ToolDesc
    {
        public static bool IsNull(ToolDesc equipment)
        {
            return equipment.ItemId == -1;
        }

        public static ToolDesc Null => NewEmpty(ItemDesc.Null.Id);

        public static ToolDesc NewEmpty(int id) => new ToolDesc
        {
            ItemId = id,
            ToolType = -1,
            Level = 0,
        };
    }

    public partial class ToolTypeDesc
    {
        public bool IsNull()
        {
            return Id == -1;
        }

        public static bool IsNull(int equipmentTypeId)
        {
            return equipmentTypeId == -1;
        }

        public static ToolTypeDesc Null => NewEmpty(-1);

        public static ToolTypeDesc NewEmpty(int id) => new ToolTypeDesc
        {
            Id = id,
            Name = "",
        };
    }

    public partial class ToolRequirement
    {
        public static bool IsNullOrEmpty(ToolRequirement equipmentRequirement)
        {
            return (equipmentRequirement.ToolType == -1) || (equipmentRequirement.Level < 0);
        }

        public static ToolRequirement Null => new ToolRequirement
        {
            ToolType = -1,
            Level = 0
        };
    }

    public partial class SkillDesc
    {
        public bool IsNull()
        {
            return Id == -1;
        }

        public static SkillDesc Null => NewEmpty(-1);

        public static SkillDesc NewEmpty(int id)
        {
            return new SkillDesc
            {
                Id = id,
                Name = "",
                Title = "",
                IconAssetName = "Skills/SkillName",
            };
        }
    }

    public partial class LevelRequirement
    {
        public static bool IsNullOrEmpty(LevelRequirement levelRequirement)
        {
            return (levelRequirement.SkillId == -1) || (levelRequirement.Level < 0);
        }

        public static LevelRequirement Null => new LevelRequirement
        {
            SkillId = -1,
            Level = 0
        };
    }

    public partial class ExperienceStack
    {
        public static bool IsNullOrEmpty(ExperienceStack experienceStack)
        {
            return (experienceStack.SkillId == -1) || (experienceStack.Quantity < 0);
        }

        public static ExperienceStack Null => new ExperienceStack
        {
            SkillId = -1,
            Quantity = 0
        };
    }

    public partial class ExperienceStackF32
    {
        public static bool IsNullOrEmpty(ExperienceStackF32 experienceStack)
        {
            return (experienceStack.SkillId == -1) || (experienceStack.Quantity < 0);
        }

        public static ExperienceStackF32 Null => new ExperienceStackF32
        {
            SkillId = -1,
            Quantity = 0
        };
    }

    public partial class WeaponTypeDesc
    {
        public bool IsNull()
        {
            return Id == -1;
        }

        public static bool IsNull(int weaponType)
        {
            return weaponType == -1;
        }

        public static WeaponTypeDesc Null => NewEmpty(-1);

        public static WeaponTypeDesc NewEmpty(int id) => new WeaponTypeDesc
        {
            Id = id,
            Name = "",
        };
    }

    public partial class BuildingDesc
    {
        public bool IsNull()
        {
            return Id == -1;
        }

        public static bool IsNull(int buildingId)
        {
            return buildingId == -1;
        }

        public static BuildingDesc Null => NewEmpty(-1);

        public static BuildingDesc NewEmpty(int id) => new BuildingDesc
        {
            Id = id,
            Name = "",
            RestedBuffDuration = 0,
            Description = "",
            Unenterable = false,
            Wilderness = false,
            ModelAssetName = "Buildings/BuildingName",
            IconAssetName = "",
            //footprint,
        };
    }

    public partial class BuildingTypeDesc
    {
        public bool IsNull()
        {
            return Id == -1;
        }

        public static bool IsNull(int buildingTypeId)
        {
            return buildingTypeId == -1;
        }

        public static BuildingTypeDesc Null => NewEmpty(-1);

        public static BuildingTypeDesc NewEmpty(int id) => new BuildingTypeDesc
        {
            Id = id,
            Name = "",
            Category = BuildingCategory.Crafting,
        };
    }

    public partial class BuildingRequirement
    {
        public static bool IsNullOrEmpty(BuildingRequirement buildingRequirement)
        {
            // Buildings of Tier 0 are valid!
            return (buildingRequirement.BuildingType == -1) || (buildingRequirement.Tier < 0);
        }

        public static BuildingRequirement Null => new BuildingRequirement
        {
            BuildingType = -1,
            Tier = 0
        };
    }

    public partial class ResourceDesc
    {
        public bool IsNull()
        {
            return Id == -1;
        }

        public static bool IsNull(int resourceId)
        {
            return resourceId == -1;
        }

        public static ResourceDesc Null => NewEmpty(-1);

        public static ResourceDesc NewEmpty(int id) => new ResourceDesc
        {
            Id = id,
            Name = (id > 0) ? "New Resource " + id : "",
            ModelAssetName = "Resources/ResourceName",
            MaxHealth = 1,
        };
    }
}