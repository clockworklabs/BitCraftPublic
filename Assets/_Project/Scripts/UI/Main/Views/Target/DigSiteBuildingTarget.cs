using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class TargetHUD
    {
        public partial class DigSiteBuildingTarget : RishElement<DigSiteBuildingTargetProps, DigSiteBuildingTargetState>, IMountingListener, IPropsListener<DigSiteBuildingTargetProps>
        {
            void IMountingListener.ElementDidMount()
            {
                TerrainChunkState.ElevationChanged += OnElevationChanged;
                SpacetimeService.conn.Db.TerraformProgressState.OnUpdate += OnTerraformProgressUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                TerrainChunkState.ElevationChanged -= OnElevationChanged;
                SpacetimeService.conn.Db.TerraformProgressState.OnUpdate -= OnTerraformProgressUpdate;
            }

            void IPropsListener<DigSiteBuildingTargetProps>.PropsDidChange(DigSiteBuildingTargetProps? prev)
            {
                if (!prev.HasValue || Props.entityId != prev.Value.entityId)
                {
                    if (!LocationState.TryGet(Props.entityId, out var locationState))
                    {
                        return;
                    }

                    var hexTile = locationState.SmallHexTileCoordinates.ParentLargeTile;
                    SetHexTile(hexTile);

                    var terrainChunk = SpacetimeService.conn.Db.TerrainChunkState.ChunkIndex.Find(locationState.ChunkIndex);
                    var offsetCoordinates = hexTile.ToOffsetCoordinates();

                    SetNaturalHeight(terrainChunk?.GetOriginalElevation(offsetCoordinates) ?? 0);
                    SetCurrentHeight(terrainChunk?.GetElevation(offsetCoordinates) ?? 0);

                    // TODO: Setup current progress
                }
            }
            void IPropsListener<DigSiteBuildingTargetProps>.PropsWillChange() { }

            protected override Element Render() => AbstractTarget.Create(
                entityId: Props.entityId,
                portrait: Props.portrait,
                name: Props.name,
                progressBar: State.digging ? EffortProgressBar.Create(value: State.progress, total: State.total) : Element.Null,
                primaryInfo: Props.primaryInfo,
                secondaryInfo1: new PropertyProps
                {
                    text = State.digging ? $"From {{0}} to {{1}}|~{State.currentHeight}|~{State.targetHeight}" : $"Current Height is {{0}}|~{State.currentHeight}",
                    icon = State.digging ? BasicIcons.Shovel : State.currentHeight > State.naturalHeight ? BasicIcons.WASDUp : State.currentHeight < State.naturalHeight ? BasicIcons.WASDDown : BasicIcons.KeyMinus
                });

            private void OnElevationChanged(TerrainChunkState oldValue, TerrainChunkState newValue, EventContext ctx, LargeHexTile changedHexTile)
            {
                if (changedHexTile != State.hexTile) return;

                SetCurrentHeight(newValue.GetElevation(changedHexTile.ToOffsetCoordinates()));
            }

            private void OnTerraformProgressUpdate(EventContext dbEvent, TerraformProgressState oldValue, TerraformProgressState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                // TODO: Use DigSiteModal as a reference
                // var prevDigElevation = State.finalDigElevation;
                //
                // SetFinalDigElevation(newValue.FinalHeightTarget);
                // SetNextDigElevation(newValue.NextHeightTarget);
                //
                // SetCompletedEffort(State.progress, newValue.Progress, newValue.GetProgress(), State.finalDigElevation != prevDigElevation);
                // SetProgress(newValue.Progress);
                //
                // SetEffort(prevDigElevation, newValue.FinalHeightTarget);
            }
        }

        [RishValueType]
        public struct DigSiteBuildingTargetProps
        {
            public ulong entityId;
            public Element portrait;
            public RishString name;
            public RishString primaryInfo;
        }

        [RishValueType]
        public struct DigSiteBuildingTargetState
        {
            public LargeHexTile hexTile;
            public int naturalHeight;
            public int currentHeight;
            public int targetHeight;
            public int progress;
            public int total;

            public bool digging => currentHeight != targetHeight && progress < total;
        }
    }
}