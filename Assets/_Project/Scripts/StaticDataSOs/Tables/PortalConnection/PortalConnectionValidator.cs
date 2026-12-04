#if UNITY_EDITOR && ODIN_INSPECTOR
using System;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using BitCraft.WorldGeneration_4_0;
using Sirenix.OdinInspector.Editor.Validation;
using UnityEngine;
using UnityEditor;

[assembly: RegisterValidationRule(typeof(PortalConnectionValidator), Name = "PortalConnection Validator",
    Description = "Gives errors if a PortalConnection's building portal and spawned portal are not " +
                  "the same building.")]
public class PortalConnectionValidator : RootObjectValidator<PortalConnection>
{
    protected override void Validate(ValidationResult result)
    {
        if (Value.entranceSpawnedPortal != null && Value.entranceBuildingPortal != null &&
            Value.entranceSpawnedPortal.building != Value.entranceBuildingPortal.building)
        {
            result.AddError("Invalid entrance spawn-portal combo.")
                .WithMetaData("Portal associated with building:", Value.entranceBuildingPortal.building)
                .WithMetaData("Spawn is building:", Value.entranceSpawnedPortal.building);
        }

        if (Value.exitSpawnedPortal != null && Value.exitBuildingPortal != null &&
            Value.exitSpawnedPortal.building != Value.exitBuildingPortal.building)
        {
            result.AddError("Invalid exit spawn-portal combo.")
                .WithMetaData("Portal associated with building:", Value.exitBuildingPortal.building)
                .WithMetaData("Spawn is building:", Value.exitSpawnedPortal.building);
        }
    }
}
#endif