using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public class InteriorSpawnRandomGroup : StaticDataScriptableObject<InteriorSpawnRandomGroupDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string groupName;

        [ListDrawerSettings(ListElementLabelName = "DisplayName"), Required]
        public List<ResourceClump> resourceClumps;

        public override string DisplayName => groupName;

        protected override InteriorSpawnRandomGroupDesc ToSats()
        {
            return new InteriorSpawnRandomGroupDesc
            {
                Id = id,
                Name = groupName,
                ResourceClumpIds = resourceClumps.Select(resourceClump => resourceClump.id).ToList()
            };
        }

        public override Action<List<InteriorSpawnRandomGroupDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportInteriorSpawnRandomGroupDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_interior_spawn_random_group_desc";
        }

        public override object GetPrimaryKey(InteriorSpawnRandomGroupDesc sat)
        {
            return sat.Id;
        }
    }
}
