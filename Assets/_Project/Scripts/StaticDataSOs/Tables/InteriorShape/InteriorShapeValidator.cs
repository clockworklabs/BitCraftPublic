#if UNITY_EDITOR && ODIN_INSPECTOR
using System;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using BitCraft.WorldGeneration_4_0;
using Sirenix.OdinInspector.Editor.Validation;
using UnityEngine;
using UnityEditor;

[assembly: RegisterValidationRule(typeof(InteriorShapeValidator), Name = "InteriorShape Validator", 
    Description = "Gives errors if an InteriorShape is larger than one chunk. " +
                  "This behaviour was ported from the server's old behaviour, with the reason being that " +
                  "'interiors are currently hard-coded to be one chunk only'.")]
public class InteriorShapeValidator : RootObjectValidator<InteriorShape>
{
    protected override void Validate(ValidationResult result)
    {
        var bounds = Value.footprint.GetBounds();
        var sizeX = bounds.xMax - bounds.xMin + 1; // Add 1 because before we convert to SATS, we reduce x/zMin by 1.
        var sizeZ = bounds.zMax - bounds.zMin + 1;

        if (sizeX >= WorldDefinition.TerrainChunkWidth * 3 || sizeZ >= WorldDefinition.TerrainChunkHeight * 3)
        {
            result.AddError($"Footprint with bounds ({sizeX}, {sizeZ}) is larger than the chunk size of " +
                            $"({WorldDefinition.TerrainChunkWidth * 3}, {WorldDefinition.TerrainChunkHeight * 3}). " +
                            $"Interiors are currently hard-coded to be one chunk only.");
        }
    }
}
#endif