#if UNITY_EDITOR && ODIN_INSPECTOR
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;
using UnityEngine;
using UnityEditor;

[assembly: RegisterValidationRule(typeof(FootprintValidator), Name = "Footprint Validator", Description = "Ensures that footprints don't have two entries with the same XZ.")]

public class FootprintValidator : ValueValidator<Footprint>
{
    protected override void Validate(ValidationResult result)
    {
        // Disabled for now, this performs terribly on large footprints.
        return;
        
        if (Value.tiles == null)
        {
            return;
        }
        
        for (int i = 0; i < Value.tiles.Count; i++)
        {
            for (int j = i + 1; j < Value.tiles.Count; j++)
            {
                if (Value.tiles[i].x == Value.tiles[j].x && Value.tiles[i].z == Value.tiles[j].z)
                {
                    result.AddError($"Footprint tiles at indeces {i} and {j} have the same XZ of " +
                                    $"({Value.tiles[i].x}, {Value.tiles[i].z}). " +
                                    $"Duplicate entries for footprints are not allowed.");
                }
            }
        }
    }
}
#endif