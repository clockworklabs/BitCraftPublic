using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class PortalConnection : StaticDataScriptableObject<InteriorPortalConnectionsDesc>
    {
        [StaticDataFilterable, Required]
        public BuildingPortal entranceBuildingPortal;

        [StaticDataFilterable]
        public InteriorSpawn entranceSpawnedPortal;

        [Required, StaticDataFilterable]
        public BuildingPortal exitBuildingPortal;

        [StaticDataFilterable]
        public InteriorSpawn exitSpawnedPortal;

        public override string DisplayName => entranceBuildingPortal != null ? entranceBuildingPortal.DisplayName : "=== Null Portal ===";

        protected override InteriorPortalConnectionsDesc ToSats()
        {
            return new InteriorPortalConnectionsDesc
            {
                Id = id,
                EntranceSpawnId = entranceSpawnedPortal != null ? entranceSpawnedPortal.id : 0,
                EntrancePortalId = entranceBuildingPortal.id,
                ExitSpawnId = exitSpawnedPortal != null ? exitSpawnedPortal.id : 0,
                ExitPortalId = exitBuildingPortal.id
            };
        }

        public override Action<List<InteriorPortalConnectionsDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportInteriorPortalConnectionsDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_interior_portal_connections_desc";
        }

        public override object GetPrimaryKey(InteriorPortalConnectionsDesc sat)
        {
            return sat.Id;
        }

    }
}



