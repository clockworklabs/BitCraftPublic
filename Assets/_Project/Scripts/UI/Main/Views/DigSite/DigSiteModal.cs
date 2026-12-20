using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class DigSiteModal : RishElement<DigSiteModalProps, DigSiteModalState>, IMountingListener, IPropsListener
    {
        public enum DigDirection
        {
            None,
            Up,
            Down
        }

        void IMountingListener.ElementDidMount()
        {
            TerrainChunkState.ElevationChanged += TerrainChunkState_OnElevationChanged;
            SpacetimeService.conn.Db.TerraformProgressState.OnUpdate += TerraformProgressState_OnUpdate;
        }

        void IMountingListener.ElementWillUnmount()
        {
            TerrainChunkState.ElevationChanged -= TerrainChunkState_OnElevationChanged;
            SpacetimeService.conn.Db.TerraformProgressState.OnUpdate -= TerraformProgressState_OnUpdate;
        }

        void IPropsListener.PropsDidChange()
        {
            InitState();
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            return InteriorModal.Create(
                entityId: Props.buildingId,
                size: Modal.Size.LG,
                title: "Terraforming Digsite",
                subtitle: $"Tier {{0}}|~{State.tier}",
                content: HStack.Create(
                    gap: 3,
                    children: new Children
                    {
                        HeightInfo.Create(
                            finalDigElevation: State.finalDigElevation,
                            elevation: State.elevation,
                            originalElevation: State.originalElevation,
                            digDirection: GetDigDirection(State.heightDifferenceCurrent),
                            progress: State.nextElevationEffort > 0 ? (float)State.completedNextEffort / State.nextElevationEffort : 0f),
                        Controls.Create(
                            buildingId: Props.buildingId,
                            elevation: State.elevation,
                            originalElevation: State.originalElevation,
                            finalDigElevation: State.effectiveFinalDigElevation,
                            completedEffort: State.completedTotalEffort,
                            totalEffort: State.totalEffort,
                            progress: State.progress,
                            digDirectionChangedAction: OnDigDirectionButtonClicked,
                            digAction: OnDig)
                    }),
                overlay: State.showCancelOverlay
                    ? new ModalOverlay(
                        border: RTLDetails.Balanced(),
                        content: VStack.Create(
                            gap: 3,
                            className: new ClassName
                            {
                                "dig-site-cancel-dialog",
                                "themed",
                                "text-azure",
                                "text-center"
                            },
                            children: new Children
                            {
                                H4.Create(text: "Are you sure?"),
                                RTL.Create(size: RTL.Size.S400, details: RTLDetails.Simple()),
                                P.Create(text: "Do you want to stop digging? <b>All progress made thus far will be discarded.</b>", enableRichText: true),
                                HStack.Create(
                                    gap: 2,
                                    className: new ClassName
                                    {
                                        "themed",
                                        "tint-wine--2"
                                    },
                                    children: new Children
                                    {
                                        SmallButton.Create(
                                            className: "flex-grow-1",
                                            label: "Stop",
                                            action: StopDigging),
                                        SmallButton.Create(
                                            className: "flex-grow-1",
                                            label: "Cancel",
                                            action: OnCancelButtonClicked)
                                    })
                            }))
                    : Element.Null);
        }

        private void InitState()
        {
            if (!BuildingState.TryGet(Props.buildingId, out var buildingState) || !LocationState.TryGet(Props.buildingId, out var locationState))
            {
                return;
            }

            var terrainChunk = SpacetimeService.conn.Db.TerrainChunkState.ChunkIndex.Find(locationState.ChunkIndex);
            var offsetCoordinates = locationState.SmallHexTileCoordinates.ParentLargeTile.ToOffsetCoordinates();

            SetTier(buildingState.Description.Level);
            SetElevation(terrainChunk.GetElevation(offsetCoordinates));
            SetOriginalElevation(terrainChunk.GetOriginalElevation(offsetCoordinates));

            var terraformProgressState = SpacetimeService.conn.Db.TerraformProgressState.EntityId.Find(Props.buildingId);
            if (terraformProgressState == null)
            {
                return;
            }

            SetFinalDigElevation(terraformProgressState.FinalHeightTarget);
            SetNextDigElevation(terraformProgressState.NextHeightTarget);

            SetTotalEffort(0);
            SetEffort(TerrainChunks.GetElevation(locationState.SmallHexTileCoordinates), terraformProgressState.FinalHeightTarget);

            SetCompletedTotalEffort(terraformProgressState.GetProgress());
            SetCompletedNextEffort(terraformProgressState.GetProgress());
            SetProgress(terraformProgressState.Progress);
        }

        private void TerrainChunkState_OnElevationChanged(TerrainChunkState oldValue, TerrainChunkState newValue, EventContext dbEvent, LargeHexTile changedLargeHexTile)
        {
            if (!LocationState.TryGet(Props.buildingId, out var locationState) || locationState.SmallHexTileCoordinates != changedLargeHexTile.CenterTile)
            {
                return;
            }

            SetElevation(newValue.GetElevation(changedLargeHexTile.ToOffsetCoordinates()));

            //reset total effort
            if (State.elevation == State.finalDigElevation)
            {
                SetTotalEffort(0);
            }
        }

        private void TerraformProgressState_OnUpdate(EventContext dbEvent, TerraformProgressState oldValue, TerraformProgressState newValue)
        {
            if (newValue.EntityId != Props.buildingId)
            {
                return;
            }

            var prevDigElevation = State.finalDigElevation;

            SetFinalDigElevation(newValue.FinalHeightTarget);
            SetNextDigElevation(newValue.NextHeightTarget);

            SetCompletedEffort(State.progress, newValue.Progress, newValue.GetProgress(), State.finalDigElevation != prevDigElevation);
            SetProgress(newValue.Progress);

            SetEffort(prevDigElevation, newValue.FinalHeightTarget);
        }

        private void OnDigDirectionButtonClicked(DigDirection digDirection)
        {
            var digDirectionDelta = digDirection switch
            {
                DigDirection.Up => 1,
                DigDirection.Down => -1,
                _ => 0
            };
            var newFinalHeight = State.effectiveFinalDigElevation + digDirectionDelta;

            var largeHexTile = LocationState.Get(Props.buildingId).SmallHexTileCoordinates.ParentLargeTile;
            RequestManager.Shared.SetTerraformFinalHeightTarget(largeHexTile, (short)newFinalHeight);

            // Refresh progress and total progress based on current step
            InitState();
        }

        private void OnDig(bool isDigging)
        {
            if (isDigging)
            {
                SetShowCancelOverlay(true);
                return;
            }

            StartDigging();
        }

        private void OnCancelButtonClicked() => SetShowCancelOverlay(false);

        private void StartDigging()
        {
            var largeHexTile = LocationState.Get(Props.buildingId).SmallHexTileCoordinates.ParentLargeTile;
            var terraformProgressState = SpacetimeService.conn.Db.TerraformProgressState.EntityId.Find(Props.buildingId);

            // Refresh progress and total progress based on current step
            InitState();

            var digDirectionDelta = GetDigDirection(State.heightDifferenceCurrent) switch
            {
                DigDirection.Up => 1,
                DigDirection.Down => -1,
                _ => 0
            };
            RequestManager.Shared.Terraform(largeHexTile, digDirectionDelta, terraformProgressState.GetProgress() == 0);
        }

        private void StopDigging()
        {
            var largeHexTile = LocationState.Get(Props.buildingId).SmallHexTileCoordinates.ParentLargeTile;

            RequestManager.Shared.CancelTerraform(largeHexTile);
            SetShowCancelOverlay(false);
        }

        public DigDirection GetDigDirection(int delta)
        {
            if (delta == 0) return DigDirection.None;
            return delta > 0 ? DigDirection.Up : DigDirection.Down;
        }

        private void SetCompletedEffort(int stateProgress, int newValueProgress, int newProgressClamped,
            bool finalHeightChanged)
        {
            if (newValueProgress < 0)
            {
                SetCompletedTotalEffort(0);
                SetCompletedNextEffort(0);
                return;
            }

            var completedEffort = State.completedTotalEffort;

            //when final height changes we don't want to incorrectly add/set progress
            if (finalHeightChanged)
            {
                return;
            }

            var stateProgressClamped = Math.Max(stateProgress, 0);

            //add the delta from the new progress from previous
            if (stateProgressClamped < newProgressClamped)
            {
                completedEffort += newProgressClamped - stateProgressClamped;
                SetCompletedTotalEffort(completedEffort);
            }
            //when terraform completes, it immediately sets progress to zero after increasing
            //the following fixes completed effort being out of sync
            else if (newProgressClamped == 0)
            {
                //8/16 (when completed is one hit away)
                if (State.completedNextEffort > 0)
                {
                    completedEffort += State.nextElevationEffort - State.completedNextEffort;
                    SetCompletedTotalEffort(completedEffort);
                }
                //0/1 (when only one hit to next)
                else if (State.nextElevationEffort > 0)
                {
                    completedEffort += State.nextElevationEffort;
                    SetCompletedTotalEffort(completedEffort);
                }
            }

            if (completedEffort >= State.totalEffort)
            {
                SetCompletedTotalEffort(newProgressClamped);
            }

            SetCompletedNextEffort(newProgressClamped);
        }

        public void SetEffort(int prevFinalHeight, int newFinalHeight)
        {
            var dir = State.heightDifferenceCurrent != 0 ? (short)(State.heightDifferenceCurrent > 0 ? 1 : -1) : 0;

            var current = State.elevation + dir;
            var heightDiffCurrentOriginal = State.heightDifferenceCurrentOriginal;

            //init at 1 to avoid immediate break from while loop
            var diffElevation =
                (short)((heightDiffCurrentOriginal) + (current - State.elevation));
            var recipe = TerraformRecipeDesc.GetRecipeByDistance(diffElevation);
            var totalEffort = recipe.ActionsCount;

            SetNextElevationEffort(totalEffort);

            //reset if new is state elevation
            if (newFinalHeight == State.elevation)
            {
                SetTotalEffort(0);
                return;
            }

            prevFinalHeight = prevFinalHeight == short.MaxValue ? State.elevation : prevFinalHeight;
            newFinalHeight = newFinalHeight == short.MaxValue ? State.elevation : newFinalHeight;
            if (prevFinalHeight == newFinalHeight)
            {
                return;
            }

            var changeSign = Math.Sign(newFinalHeight - prevFinalHeight);
            current = prevFinalHeight;
            totalEffort = State.totalEffort;
            var addFirst = dir < 0 && changeSign < 0 ||
                           dir > 0 && changeSign > 0;

            while (current != newFinalHeight)
            {
                if (addFirst)
                { current += changeSign; }

                diffElevation =
                    (short)((heightDiffCurrentOriginal) + (current - State.elevation));
                recipe = TerraformRecipeDesc.GetRecipeByDistance(diffElevation);
                totalEffort += recipe.ActionsCount * changeSign * (dir != 0 ? dir : 1);

                if (!addFirst)
                {
                    current += changeSign;
                }
            }

            SetTotalEffort(totalEffort);
        }

    }

    [RishValueType]
    public struct DigSiteModalProps
    {
        public ulong buildingId;
    }

    [RishValueType]
    public struct DigSiteModalState
    {
        public int tier;
        public short elevation;
        public short originalElevation;
        public int nextDigElevation;
        public int finalDigElevation;
        public int progress;

        public int effectiveFinalDigElevation => finalDigElevation != short.MaxValue ? finalDigElevation : elevation;

        public int completedTotalEffort;
        public int completedNextEffort;
        public int totalEffort;
        public int nextElevationEffort;
        public bool showCancelOverlay;
        public short heightDifferenceCurrent => (short)(effectiveFinalDigElevation - elevation);
        public short heightDifferenceCurrentOriginal => (short)(elevation - originalElevation);
    }
}