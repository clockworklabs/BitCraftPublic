#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor.Validation;
using UnityEngine;
using UnityEditor;
using BitCraft.StaticData;
using System;
using System.Linq;
using System.Collections.Generic;
using BitCraft.Spacetime;

[assembly: RegisterValidator(typeof(DeployableValidator))]

public class DeployableValidator : RootObjectValidator<Deployable>
{
    protected override void Validate(ValidationResult result)
    {
        var noAnimsDefined = Value.playerAnimationsInDeployableSlots == null ||
                             Value.playerAnimationsInDeployableSlots.Count == 0;
        
        if (Value.capacity > 0 && noAnimsDefined)
        {
            result.AddError("No animations have been defined for this deployable's passengers and driver.")
                .WithFix("Apply default animation", GiveDefaultAnimations);
        }

        var waterMovement = Value.movementType is MovementType.Amphibious or MovementType.Water;
        var landMovement = Value.movementType is MovementType.Amphibious or MovementType.Ground;
        if (waterMovement)
        {
            if (Value.pathfinding.minWaterDepth == 0 && Value.pathfinding.maxWaterDepth == 0)
            {
                result.AddError("A deployable that can move over water needs to have a non-zero value for pathfinding.minWaterDepth or pathfinding.maxWaterDepth");
            }
        }
        
        if (landMovement)
        {
            if (!Value.placeableOnLand)
            {
                result.AddError("A deployable that moves over land needs to be placeable on land.")
                    .WithFix("Allow placement on land", AllowLand);
            }

            var pathfindingAllowsWater = Value.pathfinding.minWaterDepth > 0 || Value.pathfinding.maxWaterDepth > 0;
            if (Value.movementType == MovementType.Ground && pathfindingAllowsWater)
            {
                result.AddError($"A deployable that moves over land shouldn't have pathfinding ({Value.pathfinding.DisplayName}) that allows water.");
            }
        }
    }

    private void GiveDefaultAnimations()
    {
        Value.playerAnimationsInDeployableSlots = new List<PlayerDeployableAnimation>()
        {
            PlayerDeployableAnimation.PassengerSitting
        };
        EditorUtility.SetDirty(Value);
    }
    
    private void AllowLand()
    {
        Value.placeableOnLand = true;
        EditorUtility.SetDirty(Value);
    }
}
#endif