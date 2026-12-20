using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class MinimapArea : RishElement<NoProps, MinimapAreaState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            Player.Local.PlayerMoved.Add(Sappy.UpdateCoordinates);
            Dimensions.OnAfterDimensionChanged += Sappy.OnDimensionChange;
            SpacetimeService.global.Db.WorldRegionNameState.OnUpdate += WorldRegionNameState_OnUpdate;
            InitialSetup();
        }

        void IMountingListener.ElementWillUnmount()
        {
            Player.Local.PlayerMoved.Remove(Sappy.UpdateCoordinates);
            Dimensions.OnAfterDimensionChanged -= Sappy.OnDimensionChange;
            SpacetimeService.global.Db.WorldRegionNameState.OnUpdate -= WorldRegionNameState_OnUpdate;
        }

        protected override Element Render()
        {
            var n = State.coordinates.Z / 3;
            var e = State.coordinates.X / 3;

            return VStack.Create(
                className: new ClassName
                {
                    "text-white",
                    "text-drop-shadow"
                },
                gap: 3,
                children: new Children
                {
                    Div.Create(
                        className: "minimap",
                        children: new Children
                        {
                            Image.Create(
                                className: new ClassName
                                {
                                    "absolute-fill",
                                    "tint-white--30"
                                },
                                spriteAddress: "UI/map-minimap-rtls"),
                            MinimapMove.Create(),
                            Buttons.Create(inInterior: State.inInterior, n: n, e: e)
                        }),
                    H5.Create(
                        className: "text-center",
                        text: State.biomeName),
                    HStack.Create(
                        className: new ClassName
                        {
                            "align-items-center",
                            State.inInterior
                                ? "hidden"
                                : null
                        },
                        gap: 3,
                        children: new Children
                        {
                            FlexibleRTL.Create(
                                className: new ClassName
                                {
                                    "flex-grow-1",
                                    "alpha-50"
                                },
                                context: UIContext.HUD),
                            H5.Create(text: !State.regionName.IsEmpty ?$"{{0}} (R{{1}})|~{State.regionName}|~{State.regionIndex}" : $"Region {{0}}|~{State.regionIndex}"),
                            FlexibleRTL.Create(
                                className: new ClassName
                                {
                                    "flex-grow-1",
                                    "alpha-50"
                                },
                                context: UIContext.HUD)
                        })
                });
        }

        private void InitialSetup()
        {
            var hexTile = Player.Local.SmallHexTileCoordinates;
            SetCoordinates(hexTile);
            SetRegionIndex(hexTile.Region.ToRegionIndex());
            UpdateBiome();
        }

        [SapTarget]
        private void UpdateCoordinates()
        {
            var hexTile = Player.Local.SmallHexTileCoordinates;
            SetCoordinates(hexTile);
            SetRegionIndex(hexTile.Region.ToRegionIndex());
            UpdateBiome();
        }

        private void SetCoordinates(SmallHexTile value) => SetCoordinates(value.ToOffsetCoordinates());

        private void UpdateBiome()
        {
            var biomeName = string.Empty;
            if (TerrainChunks.TryGetBiome(Player.Local.LargeHexTileCoordinates, out var biome) && biome != Biome.Dev)
            {
                biomeName = BiomeDesc.Get(biome)?.Name;
            }

            SetBiomeName(biomeName);
        }

        [SapTarget(typeof(Dimensions.DimensionChangeHandler))]
        private void OnDimensionChange(DimensionDescriptionState sourceDimension, DimensionDescriptionState targetDimension) => SetInInterior(Dimensions.ShouldHideMap());

        private void WorldRegionNameState_OnUpdate(Global.EventContext context, Global.WorldRegionNameState oldRow, Global.WorldRegionNameState newRow)
        {
            if (newRow.Id != State.regionIndex) return;

            Setup(newRow);
        }

        private void Setup(Global.WorldRegionNameState state) => SetRegionName(state?.PlayerFacingName);

        private void SetRegionIndex(ushort value)
        {
            RishSetRegionIndex(value);
            Setup(SpacetimeService.global.Db.WorldRegionNameState.Id.Find(value));
        }
    }

    [RishValueType]
    public struct MinimapAreaState
    {
        public bool inInterior;
        public OffsetCoordinates coordinates;
        public ushort regionIndex;
        public RishString regionName;
        public RishString biomeName;

        [Default]
        private static MinimapAreaState Default => new() { inInterior = Dimensions.ShouldHideMap() };
    }
}