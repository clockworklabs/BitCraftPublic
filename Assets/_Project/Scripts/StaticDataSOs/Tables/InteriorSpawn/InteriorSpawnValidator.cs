#if UNITY_EDITOR && ODIN_INSPECTOR
using System;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;
using UnityEngine;
using UnityEditor;

[assembly: RegisterValidationRule(typeof(InteriorSpawnValidator), Name = "InteriorSpawn Validator", 
    Description = "Gives errors if a InteriorSpawn has a null or invalid value for the type it's supposed to spawn.")]
public class InteriorSpawnValidator : RootObjectValidator<InteriorSpawn>
{
    protected override void Validate(ValidationResult result)
    {
        switch (Value.spawnType)
        {
            case InteriorSpawnType.Undefined:
                result.AddWarning("Shouldn't be undefined, right?");
                break;
            
            case InteriorSpawnType.Traveler:
                if (Value.travelerType == NpcType.None)
                {
                    result.AddError("Can't have a None traveler.");
                }
                if (Value.ruins == null)
                {
                    result.AddError("Traveler's building can't be null.");
                }
                break;
            
            case InteriorSpawnType.Chest:
                if (Value.chests == null || Value.chests.Count == 0)
                {
                    result.AddError("Unpopulated list of chests.");
                }
                break;
            
            case InteriorSpawnType.Building:
                if (Value.building == null)
                {
                    result.AddError("Can't have a null building.");
                }
                break;
            
            case InteriorSpawnType.Resource:
                if (Value.resource == null)
                {
                    result.AddError("Can't have a null resource.");
                }
                break;

            case InteriorSpawnType.InteriorSpawnRandomGroup:
                if (Value.randomGroup == null)
                {
                    result.AddError("Can't have a null interior spawn random group.");
                }
                break;
            
            case InteriorSpawnType.Enemy:
                if (Value.enemyType == null)
                {
                    result.AddError("Can't have a null enemy type.");
                }
                break;
            
            default:
                result.AddError("What on earth? You've gone out of bounds on the InteriorSpawnType enum!");
                break;
        }
    }
}
#endif
