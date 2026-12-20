using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class WaystoneModal
    {
        public partial class WaystoneEntry : RishElement<WaystoneEntryProps, WaystoneEntryState>, IMountingListener, IPropsListener
        {
            private WaystoneState Waystone { get; set; }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.RegionPopulationInfo.OnUpdate += OnRegionPopulationUpdate;
                SpacetimeService.conn.Db.TeleportationEnergyState.OnUpdate += OnTeleportationEnergyUpdate;

                Setup(TeleportationEnergyState.Get(Player.LocalEntityId));

                SetPlayerRegionIndex(Player.Local.LargeHexTileCoordinates.Region.ToRegionIndex());
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.RegionPopulationInfo.OnUpdate -= OnRegionPopulationUpdate;
                SpacetimeService.conn.Db.TeleportationEnergyState.OnUpdate -= OnTeleportationEnergyUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Waystone = SharedState.GetWaystone(Props.entityId);
                Waystone.OnDirty += OnDirty;
                InitialSetup();
                Setup(SpacetimeService.global.Db.RegionPopulationInfo.RegionId.Find(State.regionIndex));
            }
            void IPropsListener.PropsWillChange()
            {
                Waystone.OnDirty -= OnDirty;
            }

            protected override Element Render()
            {
                var disabled = Props.entityId == Props.fromEntityId;

                var content = InteractableSimpleContainer.Create(
                    type: InteractableSimpleContainer.Type.Fill,
                    disabled: disabled,
                    content: HStack.Create(
                        className: new ClassName
                        {
                            "p-3",
                            "align-items-center"
                        },
                        gap: 3,
                        children: new Children
                        {
                            VStack.Create(
                                className:"flex-grow-1",
                                gap: 1,
                                children: new Children
                                {
                                    H6.Create(text: State.claimName, skipI18N: true),
                                    P.Create(text: $"{{0}} (R{{1}}){{2}}|~{State.regionName}|~{State.regionIndex}|~{(State.playerRegionIndex == State.regionIndex ? " - Current" : null)}")
                                }),
                            State.playerRegionIndex != State.regionIndex && State.queueSize > 0
                                ? Square.Create(
                                    className: new ClassName
                                    {
                                        "p-2",
                                        "themed",
                                        "tint-azure--10",
                                        "text-azure"
                                    },
                                    children: Icon.Create(symbol: BasicIcons.Timer, size: 2))
                                : Element.Null,
                            P.Create(className: "waystone-distance-column", text: disabled ? "Here" : $"{State.distanceToPlayer}"),
                            Square.Create(
                                className: new ClassName
                                {
                                    "waystone-cost-column",
                                    "p-2",
                                    State.canTeleport
                                        ? new ClassName
                                        {

                                            "themed",
                                            "tint-azure--10",
                                            "text-azure"
                                        }
                                        : new ClassName
                                        {
                                            "tint-red--10",
                                            "text-red"
                                        }
                                },
                                children: IconLabel.Create(icon: BasicIcons.Teleport, iconSize: 2, label: $"{State.energyCost}")),
                            StopPointerDownPropagation.Create(content: SmallButton.Create(action: Sappy.ShowOnMap, icon: BasicIcons.Pin, type: SmallButton.Type.Secondary))
                        }),
                    action: ShowOverlay);

                if (Props.entityId == Props.fromEntityId)
                {
                    return content;
                }

                return LargeTooltip.Create(
                    content: content,
                    tooltip: ExtraInfo.Create(entityId: Props.entityId),
                    anchor: TooltipAnchor.RightMiddle);
            }

            private void ShowOverlay()
            {
                using (ManagedContext.New())
                {
                    OnOverlay(TeleportOverlay.Create(
                        entityId: Props.entityId,
                        teleportAction: Teleport,
                        closeOverlayAction: CloseOverlay));
                }
            }

            private void OnOverlay(Element content) => Props.onOverlay?.Invoke(content);
            private void CloseOverlay() => OnOverlay(Element.Null);

            private void Teleport() => RequestManager.Shared.StartPlayerTeleportWaystone(Props.fromEntityId, Props.entityId, State.queueSize);
            [SapTarget]
            private void ShowOnMap() => CameraController.Instance.GoToMap(Waystone.Location.CenterTile);

            private void InitialSetup()
            {
                SetClaimName(Waystone.ClaimName);
                SetRegionName(Waystone.RegionName);
                SetRegionIndex(Waystone.RegionIndex);
                OnDirty();
            }
            private void OnDirty()
            {
                SetDistanceToPlayer(Waystone.DistanceToPlayer);
                SetEnergyCost(Waystone.TeleportCost);
            }

            private void OnTeleportationEnergyUpdate(EventContext ctx, TeleportationEnergyState oldValue, TeleportationEnergyState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                Setup(newValue);
            }

            private void OnRegionPopulationUpdate(Global.EventContext ctx, Global.RegionPopulationInfo oldValue, Global.RegionPopulationInfo newValue)
            {
                if (newValue.RegionId != State.regionIndex) return;

                Setup(newValue);
            }

            private void Setup(TeleportationEnergyState state) => SetPlayerEnergy(state?.Energy ?? 0);

            private void Setup(Global.RegionPopulationInfo state) => SetQueueSize(state?.PlayersInQueue ?? 0);
        }

        [RishValueType]
        public struct WaystoneEntryProps
        {
            public ulong entityId;
            public ulong fromEntityId;

            [IgnoreComparison]
            public Action<Element> onOverlay;
        }

        [RishValueType]
        public struct WaystoneEntryState
        {
            public byte playerRegionIndex;
            public RishString claimName;
            public byte regionIndex;
            public RishString regionName;
            public int energyCost;
            public int distanceToPlayer;
            public float playerEnergy;
            public uint queueSize;

            public bool canTeleport => energyCost <= playerEnergy;
        }
    }
}