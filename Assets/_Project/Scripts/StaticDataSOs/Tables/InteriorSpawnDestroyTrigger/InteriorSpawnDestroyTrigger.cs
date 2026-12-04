using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public class InteriorSpawnDestroyTrigger : StaticDataScriptableObject<InteriorSpawnDestroyTriggerDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string triggerName;

        [LabelText("Interior Spawns To Destroy"), ListDrawerSettings(ListElementLabelName = "DisplayName"), Required]
        public List<InteriorSpawn> destroyedInteriorSpawns;

        [LabelText("Interior Spawns That Trigger Destruction"), ListDrawerSettings(ListElementLabelName = "DisplayName"), Required]
        public List<InteriorSpawn> triggerInteriorSpawns;

        [LabelText("Require All Trigger Spawns")]
        public bool requireAllTriggers;

        [LabelText("Track On-Destroy Spawned Resources")]
        [InfoBox("Keeps replacement resources associated with their interior spawn so they can be cleaned up by this trigger. Replacements count as completed until they grow back into the original resource.")]
        public bool trackOnDestroySpawnedResources;

        public override string DisplayName => triggerName;

        protected override InteriorSpawnDestroyTriggerDesc ToSats()
        {
            return new InteriorSpawnDestroyTriggerDesc
            {
                Id = id,
                Name = triggerName,
                DestroyedInteriorSpawnIds = destroyedInteriorSpawns.Select(spawn => spawn.id).ToList(),
                TriggerInteriorSpawnIds = triggerInteriorSpawns.Select(spawn => spawn.id).ToList(),
                RequireAllTriggers = requireAllTriggers,
                TrackOnDestroySpawnedResources = trackOnDestroySpawnedResources
            };
        }

        public override Action<List<InteriorSpawnDestroyTriggerDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportInteriorSpawnDestroyTriggerDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_interior_spawn_destroy_trigger_desc";
        }

        public override object GetPrimaryKey(InteriorSpawnDestroyTriggerDesc sat)
        {
            return sat.Id;
        }
    }
}
