#if UNITY_EDITOR && ODIN_INSPECTOR
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;
using UnityEditor;

[assembly: RegisterValidationRule(typeof(InteriorSpawnDestroyTriggerValidator), Name = "Interior Spawn Destroy Trigger Validator",
    Description = "Ensures an InteriorSpawnDestroyTrigger references valid resource spawns from one interior instance.")]
public class InteriorSpawnDestroyTriggerValidator : RootObjectValidator<InteriorSpawnDestroyTrigger>
{
    protected override void Validate(ValidationResult result)
    {
        ValidateSpawnList(result, Value.destroyedInteriorSpawns, "Interior Spawns To Destroy");
        ValidateSpawnList(result, Value.triggerInteriorSpawns, "Interior Spawns That Trigger Destruction");

        var interiorInstances = (Value.destroyedInteriorSpawns ?? new List<InteriorSpawn>())
            .Concat(Value.triggerInteriorSpawns ?? new List<InteriorSpawn>())
            .Where(spawn => spawn != null)
            .Select(spawn => spawn.interiorInstance)
            .Distinct()
            .ToList();
        if (interiorInstances.Count > 1)
        {
            result.AddError("All referenced interior spawns must belong to the same interior instance.");
        }

        var conflictingTrigger = AssetDatabase.FindAssets("t:InteriorSpawnDestroyTrigger")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<InteriorSpawnDestroyTrigger>)
            .FirstOrDefault(other => other != null &&
                                     other != Value &&
                                     other.trackOnDestroySpawnedResources != Value.trackOnDestroySpawnedResources &&
                                     HasSharedTriggerSpawn(Value, other));
        if (conflictingTrigger != null)
        {
            result.AddError($"Trigger spawn tracking conflicts with '{conflictingTrigger.DisplayName}'. " +
                            "Triggers that share a trigger spawn must use the same Track On-Destroy Spawned Resources setting.");
        }
    }

    private static bool HasSharedTriggerSpawn(InteriorSpawnDestroyTrigger first, InteriorSpawnDestroyTrigger second)
    {
        return (first.triggerInteriorSpawns ?? new List<InteriorSpawn>())
            .Where(spawn => spawn != null)
            .Any(spawn => (second.triggerInteriorSpawns ?? new List<InteriorSpawn>())
                .Any(otherSpawn => otherSpawn != null && otherSpawn.id == spawn.id));
    }

    private static void ValidateSpawnList(ValidationResult result, List<InteriorSpawn> spawns, string label)
    {
        if (spawns == null || spawns.Count == 0)
        {
            result.AddError($"{label} must contain at least one interior spawn.");
            return;
        }

        if (spawns.Contains(null))
        {
            result.AddError($"{label} can't contain null interior spawns.");
        }

        if (spawns.Any(spawn => spawn != null && spawn.spawnType != InteriorSpawnType.Resource &&
                                             spawn.spawnType != InteriorSpawnType.InteriorSpawnRandomGroup))
        {
            result.AddError($"{label} can only contain resource or interior-spawn-random-group spawns.");
        }
    }
}
#endif
