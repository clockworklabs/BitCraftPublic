using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public class BuildingPortal : StaticDataScriptableObject<BuildingPortalDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string portalName;

        [Required, StaticDataFilterable]
        public Building building;

        [InlineProperty]
        public XZ position;

        [StaticDataFilterable]
        public bool allowDeployables;

        [StaticDataFilterable]
        public bool enemyLock;

        public override string DisplayName => portalName;

        protected override BuildingPortalDesc ToSats()
        {
            return new BuildingPortalDesc
            {
                Id = id,
                Name = portalName,
                BuildingId = building.id,
                PosX = position.x,
                PosZ = position.z,
                AllowDeployables = allowDeployables,
                EnemyLock = enemyLock,
            };
        }

        public override Action<List<BuildingPortalDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportBuildingPortalDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_building_portal_desc";
        }

        public override object GetPrimaryKey(BuildingPortalDesc sat)
        {
            return sat.Id;
        }

    }
}