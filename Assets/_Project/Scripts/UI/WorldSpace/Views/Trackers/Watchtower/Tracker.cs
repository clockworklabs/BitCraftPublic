using System.Linq;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class WatchtowerTrackers
    {
        public partial class Tracker : RishElement<WatchtowerTrackerProps, WatchtowerTrackerState>, IMountingListener, IPropsListener<WatchtowerTrackerProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.BuildingNicknameState.OnInsert += Sappy.BuildingNicknameState_OnInsert;
                SpacetimeService.conn.Db.BuildingNicknameState.OnUpdate += Sappy.BuildingNicknameState_OnUpdate;
                SpacetimeService.global.Db.EmpireNodeState.OnUpdate += Sappy.EmpireNodeState_OnUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert += Sappy.EmpirePlayerDataState_OnInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete += Sappy.EmpirePlayerDataState_OnDelete;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += Sappy.EmpirePlayerDataState_OnUpdate;
                SpacetimeService.global.Db.EmpireNodeSiegeState.OnInsert += Sappy.EmpireNodeSiege_OnInsert;
                SpacetimeService.global.Db.EmpireNodeSiegeState.OnDelete += Sappy.EmpireNodeSiege_OnDelete;
                SpacetimeService.global.Db.EmpireNodeSiegeState.OnUpdate += Sappy.EmpireNodeSiege_OnUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.BuildingNicknameState.OnInsert -= Sappy.BuildingNicknameState_OnInsert;
                SpacetimeService.conn.Db.BuildingNicknameState.OnUpdate -= Sappy.BuildingNicknameState_OnUpdate;
                SpacetimeService.global.Db.EmpireNodeState.OnUpdate -= Sappy.EmpireNodeState_OnUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert -= Sappy.EmpirePlayerDataState_OnInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete -= Sappy.EmpirePlayerDataState_OnDelete;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= Sappy.EmpirePlayerDataState_OnUpdate;
                SpacetimeService.global.Db.EmpireNodeSiegeState.OnInsert -= Sappy.EmpireNodeSiege_OnInsert;
                SpacetimeService.global.Db.EmpireNodeSiegeState.OnDelete -= Sappy.EmpireNodeSiege_OnDelete;
                SpacetimeService.global.Db.EmpireNodeSiegeState.OnUpdate -= Sappy.EmpireNodeSiege_OnUpdate;
            }

            void IPropsListener<WatchtowerTrackerProps>.PropsDidChange(WatchtowerTrackerProps? prev)
            {
                if (prev.HasValue && prev.Value.entityId == Props.entityId) return;

                Setup(BuildingNicknameState.Get(Props.entityId));
                Setup(Global.EmpireNodeState.Get(Props.entityId));
            }
            void IPropsListener<WatchtowerTrackerProps>.PropsWillChange() { }

            protected override Element Render() => Props.show
                ? WorldSpace.Tracker.Create(
                    layer: 4,
                    trackingEntityId: Props.entityId,
                    hexTile: State.hexTile,
                    detailed: WorldSpace.Tracker.Centered(
                        zoom: MapZoom.MidFar.To(MapZoom.VeryClose),
                        normal: Content.Create(
                            state: MapTrackerState.Normal,
                            entityId: Props.entityId,
                            playerEmpireEntityId: Props.playerEmpireEntityId,
                            empireEntityId: State.empireEntityId,
                            primaryColor: State.empirePrimaryColor,
                            secondaryColor: State.empireSecondaryColor,
                            markedForSiege: State.markedForSiege,
                            underSiege: State.underSiege),
                        hovered: Content.Create(
                            state: MapTrackerState.Hovered,
                            entityId: Props.entityId,
                            playerEmpireEntityId: Props.playerEmpireEntityId,
                            empireEntityId: State.empireEntityId,
                            primaryColor: State.empirePrimaryColor,
                            secondaryColor: State.empireSecondaryColor,
                            markedForSiege: State.markedForSiege,
                            underSiege: State.underSiege),
                        pressed: Content.Create(
                            state: MapTrackerState.Pressed,
                            entityId: Props.entityId,
                            playerEmpireEntityId: Props.playerEmpireEntityId,
                            empireEntityId: State.empireEntityId,
                            primaryColor: State.empirePrimaryColor,
                            secondaryColor: State.empireSecondaryColor,
                            markedForSiege: State.markedForSiege,
                            underSiege: State.underSiege)),
                    mini: WorldSpace.Tracker.Centered(
                        zoom: MapZoom.VeryFar.To(MapZoom.MidFar) | MapZoom.Minimap,
                        normal: Content.Create(
                            mini: true,
                            state: MapTrackerState.Normal,
                            entityId: Props.entityId,
                            playerEmpireEntityId: Props.playerEmpireEntityId,
                            empireEntityId: State.empireEntityId,
                            primaryColor: State.empirePrimaryColor,
                            secondaryColor: State.empireSecondaryColor,
                            markedForSiege: State.markedForSiege,
                            underSiege: State.underSiege),
                        hovered: Content.Create(
                            mini: true,
                            state: MapTrackerState.Hovered,
                            entityId: Props.entityId,
                            playerEmpireEntityId: Props.playerEmpireEntityId,
                            empireEntityId: State.empireEntityId,
                            primaryColor: State.empirePrimaryColor,
                            secondaryColor: State.empireSecondaryColor,
                            markedForSiege: State.markedForSiege,
                            underSiege: State.underSiege),
                        pressed: Content.Create(
                            mini: true,
                            state: MapTrackerState.Pressed,
                            entityId: Props.entityId,
                            playerEmpireEntityId: Props.playerEmpireEntityId,
                            empireEntityId: State.empireEntityId,
                            primaryColor: State.empirePrimaryColor,
                            secondaryColor: State.empireSecondaryColor,
                            markedForSiege: State.markedForSiege,
                            underSiege: State.underSiege)),
                    menu: WorldSpace.Tracker.SimpleMenu.Create(
                        entityId: Props.entityId,
                        hexTile: State.hexTile,
                        title: I18N.DontLocalize(State.name),
                        subtitle: $"{{0}}'s watchtower|~{I18N.DontLocalize(State.empireName)}",
                        actionLabel: State.empireEmperorEntityId == Player.LocalEntityId && !State.underSiege ? "Transfer Ownership" : null,
                        action: Sappy.StartOwnershipTransfer),
                    hoverOverlay: ChunkCoverage.Create(
                        watchtowerEntityId: Props.entityId,
                        primaryColor: State.empirePrimaryColor,
                        secondaryColor: State.empireSecondaryColor))
                : Element.Null;

            [SapTarget]
            private void StartOwnershipTransfer()
            {
                using (ManagedContext.New())
                {
                    UIState.ShowTakeover(TransferWatchtowerOwnership.BuildTakeover(Props.entityId));
                }
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, BuildingNicknameState>.RowEventHandler))]
            private void BuildingNicknameState_OnInsert(EventContext context, BuildingNicknameState row)
            {
                if (row.EntityId != Props.entityId) return;

                Setup(row);
            }
            [SapTarget(typeof(RemoteTableHandle<EventContext, BuildingNicknameState>.UpdateEventHandler))]
            private void BuildingNicknameState_OnUpdate(EventContext context, BuildingNicknameState oldRow, BuildingNicknameState newRow)
            {
                if (newRow.EntityId != Props.entityId) return;

                Setup(newRow);
            }

            [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpireNodeState>.UpdateEventHandler))]
            private void EmpireNodeState_OnUpdate(Global.EventContext context, Global.EmpireNodeState oldRow, Global.EmpireNodeState newRow)
            {
                if (newRow.EntityId != Props.entityId) return;

                Setup(newRow);
            }

            [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpirePlayerDataState>.RowEventHandler))]
            private void EmpirePlayerDataState_OnInsert(Global.EventContext context, Global.EmpirePlayerDataState row)
            {
                if (row.EmpireEntityId != State.empireEntityId || !row.IsEmperor) return;

                SetEmpireEmperorEntityId(row.EntityId);
            }
            [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpirePlayerDataState>.RowEventHandler))]
            private void EmpirePlayerDataState_OnDelete(Global.EventContext context, Global.EmpirePlayerDataState row)
            {
                if (row.EmpireEntityId != State.empireEntityId || row.EntityId != State.empireEmperorEntityId) return;

                SetEmpireEmperorEntityId(0);
            }
            [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpirePlayerDataState>.UpdateEventHandler))]
            private void EmpirePlayerDataState_OnUpdate(Global.EventContext context, Global.EmpirePlayerDataState oldRow, Global.EmpirePlayerDataState newRow)
            {
                if (newRow.EmpireEntityId != State.empireEntityId || !newRow.IsEmperor) return;

                SetEmpireEmperorEntityId(newRow.EntityId);
            }

            [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpireNodeSiegeState>.RowEventHandler))]
            private void EmpireNodeSiege_OnInsert(Global.EventContext context, Global.EmpireNodeSiegeState row)
            {
                if (row.BuildingEntityId != Props.entityId || row.EmpireEntityId != Props.playerEmpireEntityId)
                {
                    return;
                }

                Setup(row);
            }
            [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpireNodeSiegeState>.RowEventHandler))]
            private void EmpireNodeSiege_OnDelete(Global.EventContext context, Global.EmpireNodeSiegeState row)
            {
                if (row.EntityId != State.siegeEntityId)
                {
                    return;
                }

                Setup((Global.EmpireNodeSiegeState)null);
            }
            [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpireNodeSiegeState>.UpdateEventHandler))]
            private void EmpireNodeSiege_OnUpdate(Global.EventContext context, Global.EmpireNodeSiegeState oldRow, Global.EmpireNodeSiegeState newRow)
            {
                if (newRow.EntityId != State.siegeEntityId)
                {
                    return;
                }

                Setup(newRow);
            }

            private void Setup(BuildingNicknameState state) => SetName(state?.CensoredNickname);
            private void Setup(Global.EmpireNodeState state)
            {
                SetEmpireEntityId(state?.EmpireEntityId ?? 0);
                SetHexTile(state?.Location ?? default);

                Setup(Global.EmpireState.Get(State.empireEntityId));
                SetEmpireEmperorEntityId(SpacetimeService.global.Db.EmpirePlayerDataState.EmpireEntityId.Filter(State.empireEntityId).FirstOrDefault(s => s.IsEmperor)?.EntityId ?? 0);
                Setup(Global.EmpireNodeSiegeState.Get(Props.entityId, State.empireEntityId));
            }
            private void Setup(Global.EmpireState state)
            {
                SetEmpireName(state?.CensoredName);
                SetEmpirePrimaryColor(state?.Color1 ?? default);
                SetEmpireSecondaryColor(state?.Color2 ?? default);
            }

            private void Setup(Global.EmpireNodeSiegeState state)
            {
                if (state == null)
                {
                    SetSiegeEntityId(0);
                    SetMarkedForSiege(false);
                    SetUnderSiege(false);
                    return;
                }

                SetSiegeEntityId(state.EntityId);

                if (state.EmpireEntityId == State.empireEntityId)
                {
                    SetMarkedForSiege(false);
                    SetUnderSiege(state.Active);
                }
                else
                {
                    SetMarkedForSiege(true);
                    SetUnderSiege(false);
                }
            }
        }

        [RishValueType]
        public struct WatchtowerTrackerProps
        {
            public ulong entityId;
            public bool show;
            public ulong playerEmpireEntityId;
        }

        [RishValueType]
        public struct WatchtowerTrackerState
        {
            public SmallHexTile hexTile;
            public ulong empireEntityId;
            public ulong empireEmperorEntityId;
            public RishString name;
            public RishString empireName;
            public Color empirePrimaryColor;
            public Color empireSecondaryColor;
            public ulong siegeEntityId;
            public bool markedForSiege;
            public bool underSiege;
        }
    }
}