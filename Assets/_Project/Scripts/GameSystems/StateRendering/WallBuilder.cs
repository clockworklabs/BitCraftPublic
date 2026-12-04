using BitCraft.GameSystems.AssetManagement;
using System;
using System.Collections.Generic;
using UnityEngine;
using BitCraft.Spacetime;
using BitCraft;

// TODO: This class has a number of hard coded values
// This should somehow be refactored eventually, but it's tricky
public class WallBuilder : MonoBehaviour
{
    public static WallBuilder Shared;

    public Dictionary<(string, string), GameObject> PieceModels = new Dictionary<(string, string), GameObject>();

    private void Awake()
    {
        if (Shared == null)
        {
            Shared = this;
        }
        else if (Shared != this)
        {
            Destroy(gameObject);
        }
    }

    public void LoadAssets(Action done)
    {
        var totalCount = 6;
        var currentCount = 0;
        new List<string>
        {
            "LV.1",
            "LV.2",
            "LV.3"
        }.ForEach(buildingLevel =>
        {
            var pieceNames = new List<string>
            {
                "WallCorner",
                "WallStraight",
                "WallConnector"
            };
            foreach (var pieceName in pieceNames)
            {
                var address = $"Buildings/{pieceName} {buildingLevel}";
                AddressableAssetsManager.LoadPrefab(address, model =>
                {
                    ++currentCount;
                    if (model != null)
                    {
                        PieceModels.Add((buildingLevel, pieceName), model);
                    }
                    else
                    {
                        Debug.Log("Could not load: " + address);
                    }
                    if (currentCount == totalCount)
                    {
                        done();
                    }
                });
            }
        });
    }

    public GameObject SpawnComponents(BuildingState building, HexCoordinates coords)
    {
        var o = new GameObject("building-module");

        foreach (var component in SpawnBaseComponents(building, coords))
        {
            component.transform.SetParent(o.transform, false);
        }

        return o;
    }

    // TODO: This should probably be deprecated
    public string BuildingStyle(int level)
    {
        if (level <= 5)
        {
            return "LV.1";
        }

        if (level <= 10)
        {
            return "LV.2";
        }

        return "LV.3";
    }

    private IEnumerable<GameObject> SpawnBaseComponents(BuildingState building, HexCoordinates coord)
    {
        yield break;
        //Pretty sure this isn't used anymore
        /*
        var list = new List<GameObject>();

        var neighbors = new List<HexCoordinates>();
        var vem = MainSceneController.Shared.VisibleEntityManager;
        foreach (var direction in HexDirectionExtensions.Flat)
        {
            var neighborCoords = coord.Neighbor(direction);
            var nextNeighborState = vem.GetPseudoBuildingState(neighborCoords);
            if (nextNeighborState != null)
            {
                var otherBuilding = Building.Get(nextNeighborState.BuildingDescriptionId);
                if (otherBuilding.HasCategory(BuildingTypeCategory.Wall))
                {
                    neighbors.Add(neighborCoords);
                }
            }
        }

        var buildingStyle = BuildingStyle(Building.Get(building.BuildingDescriptionId).Level);

        if (neighbors.Count == 2)
        {
            var d0 = coord.DirectionOfNeighbor(neighbors[0]);
            var d1 = coord.DirectionOfNeighbor(neighbors[1]);
            if (d1.Value.Opposite().Equals(d0))
            {
                var wallStraightPrefab = PieceModels[(buildingStyle, "WallStraight")];
                var piece = Instantiate(wallStraightPrefab);
                piece.transform.forward = d1.Value.Forward();
                list.Add(piece);
                return list;
            }
        }

        var wallCornerPrefab = PieceModels[(buildingStyle, "WallCorner")];
        var corner = Instantiate(wallCornerPrefab);
        corner.transform.forward = building.Direction.Forward();
        list.Add(corner);
        foreach (var neighbor in neighbors)
        {
            var d = coord.DirectionOfNeighbor(neighbor).Value;
            var wallConnectorPrefab = PieceModels[(buildingStyle, "WallConnector")];
            var connector = Instantiate(wallConnectorPrefab);
            connector.transform.forward = d.Forward();
            connector.transform.localPosition += connector.transform.forward * (1.5f * HexMetrics.InnerRadius / 2f);
            list.Add(connector);
        }

        return list;//*/
    }
}