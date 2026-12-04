#if UNITY_EDITOR && ODIN_INSPECTOR
using System;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using BitCraft.WorldGeneration_4_0;
using Sirenix.OdinInspector.Editor.Validation;
using UnityEngine;
using UnityEditor;

[assembly: RegisterValidationRule(typeof(BuildingInteriorNetworkValidator), Name = "BuildingInteriorNetwork Validator",
    Description = "Gives errors if a Building has an interior, but no portals to reach it.")]
public class BuildingInteriorNetworkValidator : RootObjectValidator<BuildingInteriorNetwork>
{
    protected override void Validate(ValidationResult result)
    {
        if (Value.building == null)
        {
            return;
        }
        
        var portals = StaticDataCache<BuildingPortal>.Get()
            .Where(p => p.building != null && p.building == Value.building).ToList();

        if (portals.Count == 0)
        {
            result.AddError(
                $"Building {Value.building.DisplayName} is marked as having an interior but has no building portals defined.");
            return;
        }

        var connectedInteriors = portals
            .SelectMany(p => StaticDataCache<PortalConnection>.Get().Where(conn => conn.entranceBuildingPortal == p))
            .Select(conn => conn.exitSpawnedPortal.interiorInstance)
            .ToList();

        if (connectedInteriors.Count == 0)
        {
            result.AddError(
                $"Building {Value.building.DisplayName} is marked as having an interior but has no entrance portal connection.");
        }
        
        // TODO: Portal InteriorSpawn respawn flag must be false.
        // TODO: A PortalConnection associated with each InteriorSpawn in the connectedInteriors that has no exit InteriorSpawn must have its exit portal Building equal to this network's Building.
        // TODO: Check for portals not connected to anything.
        // TODO: Check that ancient ruins have at least one spawn that can trigger collapse.
        // TODO: Ensure we have an exit for the building.
        // See old static_data_verifier.rs:217 and down for these.
    }
}
#endif