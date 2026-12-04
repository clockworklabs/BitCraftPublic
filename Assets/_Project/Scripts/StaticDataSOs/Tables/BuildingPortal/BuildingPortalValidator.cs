#if UNITY_EDITOR && ODIN_INSPECTOR
using System;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using BitCraft.WorldGeneration_4_0;
using Sirenix.OdinInspector.Editor.Validation;
using UnityEngine;
using UnityEditor;

[assembly: RegisterValidationRule(typeof(BuildingPortalValidator), Name = "BuildingPortal Validator",
    Description = "Gives warnings if a BuildingPortal's footprint isn't on walkable tiles. ")]
public class BuildingPortalValidator : RootObjectValidator<BuildingPortal>
{
    protected override void Validate(ValidationResult result)
    {
        var building = Value.building;
        if (building == null)
        {
            return;
        }

        if (building.footprint.tiles == null || building.footprint.tiles.Count == 0)
        {
            result.AddWarning("Building has no footprint.");
            return;
        }

        var tile = building.footprint.tiles.Select(t => (Footprint.Tile?)t)
            .FirstOrDefault(t => t.Value.x == Value.position.x && t.Value.z == Value.position.z);
        if (!tile.HasValue)
        {
            result.AddWarning("Portal is not on its building's footprint and my be inaccessible.")
                .WithMetaData("Portal position", Value.position);
            return;
        }

        if (tile.Value.type != FootprintType.Walkable)
        {
            result.AddWarning("Portal is not on a walkable tile and my be inaccessible.")
                .WithMetaData("Portal position", Value.position)
                .WithMetaData("Tile type", tile.Value.type);
        }
    }
}
#endif