using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine.AddressableAssets;

namespace BitCraft.StaticData
{
    public class Elevator : StaticDataScriptableObject<ElevatorDesc>
    {
        [StaticDataFilterable, Required]
        public Building building;

        public ushort maxCliffHeight;

        public float speed;

        [UnityEngine.Serialization.FormerlySerializedAs("UsableWithVehicle")]
        public bool usableWithDeployable;

        [Required]
        public AssetReference topPlatformAddress;

        [Required]
        public AssetReference basketAddress;

        [Required]
        public AssetReference bottomPlatformAddress;

        public override string DisplayName => building != null ? building.DisplayName : "=== Null Building ===";

        protected override ElevatorDesc ToSats()
        {
            return new ElevatorDesc
            {
                BuildingId = building != null ? building.id : 0,
                MaxCliffHeight = maxCliffHeight,
                Speed = speed,
                UsableWithDeployable = usableWithDeployable,
                TopPlatformAddress = topPlatformAddress.RuntimeKey.ToString(),
                BasketAddress = basketAddress.RuntimeKey.ToString(),
                BottomPlatformAddress = bottomPlatformAddress.RuntimeKey.ToString(),
            };
        }

        public override Action<List<ElevatorDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportElevatorDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_elevator_desc";
        }

        public override object GetPrimaryKey(ElevatorDesc sat)
        {
            return sat.BuildingId;
        }

    }
}



