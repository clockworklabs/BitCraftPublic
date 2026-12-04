using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BitCraft.Spacetime;
using Newtonsoft.Json.Linq;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    [Serializable]
    public struct Footprint
    {
        [Serializable]
        public struct Tile
        {
            [HorizontalGroup(80), LabelWidth(15)]
            public int x;

            [HorizontalGroup(80), LabelWidth(15)]
            public int z;

            [HorizontalGroup, HideLabel]
            public FootprintType type;

            public XZ xz => new XZ(x, z);

            public Tile(int x, int z, FootprintType type)
            {
                this.x = x;
                this.z = z;
                this.type = type;
            }

            public Tile(XZ xz, FootprintType type)
            {
                this.x = xz.x;
                this.z = xz.z;
                this.type = type;
            }

            public FootprintTile ToSats()
            {
                return new FootprintTile { X = x, Z = z, FootprintType = type };
            }

            public Tile AddPosition(XZ delta)
            {
                return new Tile(this.xz + delta, this.type);
            }

            public Tile RotateAround(XZ center, int steps = 0)
            {
                Tile rotated = new Tile(this.xz.RotateAround(center, steps), this.type);

                return rotated;
            }

            public Tile RotateAround(XZ center, HexDirection hexDirection)
            {
                if (hexDirection == HexDirection.N)
                {
                    Tile rotated = new Tile(this.xz, this.type);
                    return rotated;
                }
                else
                {
                    Tile rotated = new Tile(this.xz.RotateAround(center, hexDirection), this.type);
                    return rotated;
                }
            }

            public bool EqualPositions(XZ offsetCoordinates)
            {
                return this.xz == offsetCoordinates;
            }
        }

        [Serializable]
        public struct Bounds
        {
            [HideInInspector]
            public int xMin;
            [HideInInspector]
            public int xMax;
            [HideInInspector]
            public int zMin;
            [HideInInspector]
            public int zMax;

            [PureLabel]
            private string BoundsLabel => $"[({xMin}, {zMin}), ({xMax}, {zMax})]";
        }

        [InlineProperty, ShowInInspector, LabelText("Bounds"), HideLabel]
        private Bounds _bounds;

        [OnValueChanged(nameof(GetBounds), true)]
        public List<Tile> tiles;

        public List<FootprintTile> ToSats()
        {
            return tiles?.Select(tile => tile.ToSats()).ToList();
        }

        public Footprint(string csvJson)
        {
            _bounds = new();
            if (string.IsNullOrEmpty(csvJson))
            {
                tiles = null;
                return;
            }

            csvJson = csvJson.Replace("\"\"", "\"");
            if (csvJson.StartsWith("\"") && csvJson.EndsWith("\""))
            {
                csvJson = csvJson.Substring(1, csvJson.Length - 2);
            }

            tiles = JArray.Parse(csvJson).Children<JObject>()
                .Select(jObj => new Tile
                {
                    x = (int)jObj["x"],
                    z = (int)jObj["z"],
                    type = Enum.Parse<FootprintType>((string)jObj["type"], true)
                }).ToList();
        }

        [OnInspectorInit]
        public Bounds GetBounds()
        {
            if (tiles == null || tiles.Count == 0)
            {
                return default;
            }

            _bounds = tiles.Aggregate(
            seed: new Bounds
            {
                xMin = int.MaxValue,
                xMax = int.MinValue,
                zMin = int.MaxValue,
                zMax = int.MinValue
            },
            func: (bounds, tile) => new Bounds()
            {
                xMin = Mathf.Min(bounds.xMin, tile.x),
                xMax = Mathf.Max(bounds.xMax, tile.x),
                zMin = Mathf.Min(bounds.zMin, tile.z),
                zMax = Mathf.Max(bounds.zMax, tile.z),
            });

            return _bounds;
        }

        public override string ToString()
        {
            var builder = new StringBuilder("Footprint:\n");
            if (tiles == null)
            {
                builder.Append("Null");
                return builder.ToString();
            }

            foreach (var tile in tiles)
            {
                builder.Append("[ x: ").Append(tile.x).Append(" z: ").Append(tile.z).Append(" type: ")
                    .Append(tile.type).Append(" ]\n");
            }
            return builder.ToString();
        }
    }
}