using System;
using System.Linq;
using BitCraft.Spacetime;
using Motion;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public static partial class RegionTravelState
    {
        public enum TravelDirection { None, North, NorthEast, East, SouthEast, South, SouthWest, West, NorthWest }
        private const int PreparationSeconds = 5;

        public static Action<TravelDirection, byte> OnNewTarget;
        public static Action<bool> OnPreparation;

        private static Vector2Int ChunkSize = new(TerrainChunkState.Width, TerrainChunkState.Height);
        private static int CrossoverDistance;

        private static RegionCoordinates RegionCoordinates { get; set; }
        private static Vector2Int RegionSize { get; set; }
        private static int RegionCountSqrt { get; set; }

        private static Player LocalPlayer { get; set; }

        private static LargeHexTile _playerPosition;
        private static LargeHexTile PlayerPosition
        {
            get => _playerPosition;
            set
            {
                if (_playerPosition == value) return;
                _playerPosition = value;
                Setup();
            }
        }

        public static byte TargetIndex { get; private set; }
        private static TravelDirection _direction;
        public static TravelDirection Direction
        {
            get => _direction;
            private set
            {
                if (_direction == value) return;

                _direction = value;

                if (value != TravelDirection.None)
                {
                    var targetCoordinates = GetTargetCoordinatesForDirection(value);
                    TargetIndex = targetCoordinates.ToRegionIndex();
                }

                OnNewTarget?.Invoke(value, TargetIndex);
            }
        }

        private static bool _preparingToTravel;
        public static bool PreparingToTravel
        {
            get => _preparingToTravel;
            private set
            {
                _preparingToTravel = value;
                OnPreparation?.Invoke(value);
            }
        }

        private static CountdownId TravelCountdown { get; set; }

        private static float _preparationRemainingTime;
        public static float PreparationRemainingTime
        {
            get => PreparingToTravel ? _preparationRemainingTime : -1;
            private set => _preparationRemainingTime = value;
        }

        static RegionTravelState()
        {
            GameInitializer.OnLoadingScreenEnd += InitialSetup;

            InitialSetup();
        }

        private static void InitialSetup()
        {
            var connection = SpacetimeService.conn;
            var localPlayer = Player.Local;
            if (connection == null || localPlayer == null) return;

            var parameters = ParametersDesc.Values;
            var regionInfo = connection.Db.WorldRegionState.Iter().FirstOrDefault();
            if (parameters == null || regionInfo == null) return;

            if (LocalPlayer != null)
            {
                LocalPlayer.PlayerMoved.Remove(Sappy.UpdatePlayerPosition);
            }

            LocalPlayer = localPlayer;
            LocalPlayer.PlayerMoved.Add(Sappy.UpdatePlayerPosition);

            CrossoverDistance = parameters.RegionCrossoverDistanceLargeTiles;
            RegionCoordinates = RegionCoordinates.FromRegionIndex(regionInfo);
            RegionSize = new Vector2Int(regionInfo.RegionWidthChunks, regionInfo.RegionHeightChunks);
            RegionCountSqrt = regionInfo.RegionCountSqrt;

            UpdatePlayerPosition();
        }

        public static bool StartTravel()
        {
            if (PreparingToTravel) return false;
            if (Direction == TravelDirection.None) return false;

            PreparingToTravel = true;
            TravelCountdown.Stop();
            TravelCountdown = DoMotion.Countdown(PreparationSeconds, Travel).OnStep(CountdownTick);

            return true;
        }

        public static bool CancelTravel()
        {
            if (!PreparingToTravel) return false;

            PreparingToTravel = false;
            TravelCountdown.Stop();

            return true;
        }

        private static void Travel()
        {
            if (CancelTravel())
            {
                RequestManager.Shared.PlayerRegionCrossover();
            }
        }

        private static void CountdownTick(float remaining) => PreparationRemainingTime = remaining;

        [SapTarget]
        private static void UpdatePlayerPosition()
        {
            if (PreparingToTravel)
            {
                CancelTravel();
            }

            PlayerPosition = Player.Local.LocalFloatCoordinates.ParentLargeTile;
        }
        private static void Setup()
        {
            Direction = TravelDirection.None;
            if (PlayerPosition.Dimension != Dimensions.OVERWORLD)
            {
                return;
            }

            var vec2 = new Vector2Int(RegionCoordinates.X, RegionCoordinates.Z);

            var minCoord = vec2 * RegionSize * ChunkSize;
            var maxCoord = minCoord + RegionSize * ChunkSize;

            var offsetCoordinates = PlayerPosition.ToOffsetCoordinates();

            bool north, south;
            if (offsetCoordinates.Z - CrossoverDistance < minCoord.y && RegionCoordinates.Z > 0)
            {
                north = false;
                south = true;
            }
            else if (offsetCoordinates.Z + CrossoverDistance > maxCoord.y && RegionCoordinates.Z < RegionCountSqrt - 1)
            {
                north = true;
                south = false;
            }
            else
            {
                north = false;
                south = false;
            }

            bool east, west;
            if (offsetCoordinates.X - CrossoverDistance < minCoord.x && RegionCoordinates.X > 0)
            {
                east = false;
                west = true;
            }
            else if (offsetCoordinates.X + CrossoverDistance > maxCoord.x && RegionCoordinates.X < RegionCountSqrt - 1)
            {
                east = true;
                west = false;
            }
            else
            {
                east = false;
                west = false;
            }

            TravelDirection travelDirection;
            if (north)
            {
                if (east)
                {
                    travelDirection = TravelDirection.NorthEast;
                }
                else if (west)
                {
                    travelDirection = TravelDirection.NorthWest;
                }
                else
                {
                    travelDirection = TravelDirection.North;
                }
            }
            else if (south)
            {
                if (east)
                {
                    travelDirection = TravelDirection.SouthEast;
                }
                else if (west)
                {
                    travelDirection = TravelDirection.SouthWest;
                }
                else
                {
                    travelDirection = TravelDirection.South;
                }
            }
            else if (east)
            {
                travelDirection = TravelDirection.East;
            }
            else if (west)
            {
                travelDirection = TravelDirection.West;
            }
            else
            {
                travelDirection = TravelDirection.None;
            }

            var targetCoordinates = GetTargetCoordinatesForDirection(travelDirection);
            var index = targetCoordinates.ToRegionIndex();
            if (!BitCraft.Global.RegionControlInfo.CanTransferToRegion(index))
            {
                return;
            }

            Direction = travelDirection;
        }

        private static RegionCoordinates GetTargetCoordinatesForDirection(TravelDirection dir)
        {
            return dir switch
            {
                TravelDirection.North => new RegionCoordinates
                {
                    X = RegionCoordinates.X,
                    Z = (byte)(RegionCoordinates.Z + 1)
                },
                TravelDirection.NorthEast => new RegionCoordinates
                {
                    X = (byte)(RegionCoordinates.X + 1),
                    Z = (byte)(RegionCoordinates.Z + 1)
                },
                TravelDirection.East => new RegionCoordinates
                {
                    X = (byte)(RegionCoordinates.X + 1),
                    Z = RegionCoordinates.Z
                },
                TravelDirection.SouthEast => new RegionCoordinates
                {
                    X = (byte)(RegionCoordinates.X + 1),
                    Z = (byte)(RegionCoordinates.Z - 1)
                },
                TravelDirection.South => new RegionCoordinates
                {
                    X = RegionCoordinates.X,
                    Z = (byte)(RegionCoordinates.Z - 1)
                },
                TravelDirection.SouthWest => new RegionCoordinates
                {
                    X = (byte)(RegionCoordinates.X + 1),
                    Z = (byte)(RegionCoordinates.Z - 1)
                },
                TravelDirection.West => new RegionCoordinates
                {
                    X = (byte)(RegionCoordinates.X - 1),
                    Z = RegionCoordinates.Z
                },
                TravelDirection.NorthWest => new RegionCoordinates
                {
                    X = (byte)(RegionCoordinates.X - 1),
                    Z = (byte)(RegionCoordinates.Z + 1)
                },
                _ => RegionCoordinates,
            };
        }
    }
}