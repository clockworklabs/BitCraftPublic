#if UNITY_EDITOR && ODIN_INSPECTOR
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;
using UnityEngine;
using UnityEditor;

[assembly:
    RegisterValidationRule(typeof(LootChestValidator), Name = "LootChest Validator",
        Description =
            "Ensures that LootChests always have at least one LootTable if they're set to explicit.")]

public class LootChestValidator : RootObjectValidator<LootChest>
{
    protected override void Validate(ValidationResult result)
    {
        if (!Value.autoGenTables && (Value.lootTables == null || Value.lootTables.Count == 0))
        {
            result.AddError("LootChest is set to explicitly defined loot tables, but the loot table list is empty.");
        }
    }
}
#endif