using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.GameSystems.AssetManagement;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.Assertions;

namespace HexGridUtil
{
    public enum InteriorToolMode1
    {
        Selection,
        AddWalkable,
        SetCenter,
        PlaceBuilding,
        PlaceResourceClumps,
        PlaceResource,
        PlaceLootChest,
        PlacePaving,
        RotateSpawnItemRight,
        RotateSpawnItemLeft,
        PlaceBuildingSpawnBuilding,
    }

    public enum InteriorToolMode2
    {
        None,
        InteriorShape,
        InteriorInstance,
        ResourceClumps,
        PlaceBuildingSpawnBuilding,
    }

    public static class EnumUtils
    {
        public static HexDirection GetNext(this HexDirection value)
        {
            return (from HexDirection val in Enum.GetValues(typeof(HexDirection))
                    where val > value
                    orderby val
                    select val).DefaultIfEmpty().First();
        }
    }
}