using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Sappy;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class ClaimTrackers
    {
        public partial class AbstractTracker : RishElement<AbstractTrackerProps, AbstractTrackerState>, IMountingListener, IPropsListener<AbstractTrackerProps>
        {
            private const int DestinationWaystoneTechId = 1775534556;

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ClaimState.OnUpdate += Sappy.ClaimState_OnUpdate;
                SpacetimeService.conn.Db.ClaimLocalState.OnUpdate += Sappy.ClaimLocalState_OnUpdate;
                SpacetimeService.conn.Db.ClaimTechState.OnInsert += Sappy.ClaimTechState_OnInsert;
                SpacetimeService.conn.Db.ClaimTechState.OnUpdate += Sappy.ClaimTechState_OnUpdate;
                SpacetimeService.conn.Db.ClaimTechState.OnDelete += Sappy.ClaimTechState_OnDelete;
                SpacetimeService.conn.Db.WaystoneState.OnInsert += Sappy.WaystoneState_OnInsertOrDelete;
                SpacetimeService.conn.Db.WaystoneState.OnDelete += Sappy.WaystoneState_OnInsertOrDelete;
                SpacetimeService.conn.Db.WaystoneState.OnUpdate += Sappy.WaystoneState_OnUpdate;
                SpacetimeService.conn.Db.KnowledgeClaimState.OnUpdate += Sappy.KnowledgeClaimState_OnUpdate;
                SpacetimeService.global.Db.EmpireSettlementState.OnUpdate += Sappy.EmpireSettlementState_OnUpdate;
                SpacetimeService.global.Db.EmpireState.OnUpdate += Sappy.EmpireState_OnUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ClaimState.OnUpdate -= Sappy.ClaimState_OnUpdate;
                SpacetimeService.conn.Db.ClaimLocalState.OnUpdate -= Sappy.ClaimLocalState_OnUpdate;
                SpacetimeService.conn.Db.ClaimTechState.OnInsert -= Sappy.ClaimTechState_OnInsert;
                SpacetimeService.conn.Db.ClaimTechState.OnUpdate -= Sappy.ClaimTechState_OnUpdate;
                SpacetimeService.conn.Db.ClaimTechState.OnDelete -= Sappy.ClaimTechState_OnDelete;
                SpacetimeService.conn.Db.WaystoneState.OnInsert -= Sappy.WaystoneState_OnInsertOrDelete;
                SpacetimeService.conn.Db.WaystoneState.OnDelete -= Sappy.WaystoneState_OnInsertOrDelete;
                SpacetimeService.conn.Db.WaystoneState.OnUpdate -= Sappy.WaystoneState_OnUpdate;
                SpacetimeService.conn.Db.KnowledgeClaimState.OnUpdate -= Sappy.KnowledgeClaimState_OnUpdate;
                SpacetimeService.global.Db.EmpireSettlementState.OnUpdate -= Sappy.EmpireSettlementState_OnUpdate;
                SpacetimeService.global.Db.EmpireState.OnUpdate -= Sappy.EmpireState_OnUpdate;
            }

            void IPropsListener<AbstractTrackerProps>.PropsDidChange(AbstractTrackerProps? prev)
            {
                if (prev.HasValue && prev.Value.entityId == Props.entityId) return;

                Setup(ClaimState.Get(Props.entityId));
                Setup(ClaimLocalState.Get(Props.entityId));
                Setup(ClaimTechState.Get(Props.entityId));
                SetupDiscovered();
                Setup(Global.EmpireSettlementState.Get(State.buildingEntityId));
            }
            void IPropsListener<AbstractTrackerProps>.PropsWillChange() { }

            protected override Element Render()
            {
                if (Props.hideHomesteads && State.isHomestead) return Element.Null;

                if (Props.tierRange is { } range && (State.tier < range.x || State.tier > range.y))
                {
                    return Element.Null;
                }

                if (State.isSettlement)
                {
                    if (State.isCapital)
                    {
                        return CapitalTracker.Create(
                            entityId: Props.entityId,
                            buildingEntityId: State.buildingEntityId,
                            show: Props.show,
                            hexTile: State.hexTile,
                            name: State.name,
                            supplied: State.supplied,
                            empireName: State.empireName,
                            empirePrimaryColor: State.empirePrimaryColor,
                            empireSecondaryColor: State.empireSecondaryColor,
                            tier: State.tier,
                            isLocalPlayerHome: Props.isLocalPlayerHome,
                            isLocalPlayerTeleport: Props.isLocalPlayerTeleport,
                            waystoneEntityId: State.waystoneEntityId,
                            waystoneHexTile: State.waystoneHexTile,
                            discovered: State.discovered);
                    }

                    return SettlementTracker.Create(
                        entityId: Props.entityId,
                        buildingEntityId: State.buildingEntityId,
                        show: Props.show,
                        hexTile: State.hexTile,
                        name: State.name,
                        supplied: State.supplied,
                        empireName: State.empireName,
                        empirePrimaryColor: State.empirePrimaryColor,
                        empireSecondaryColor: State.empireSecondaryColor,
                        tier: State.tier,
                        isLocalPlayerHome: Props.isLocalPlayerHome,
                        isLocalPlayerTeleport: Props.isLocalPlayerTeleport,
                        waystoneEntityId: State.waystoneEntityId,
                        waystoneHexTile: State.waystoneHexTile,
                        discovered: State.discovered);
                }

                return ClaimTracker.Create(
                    entityId: Props.entityId,
                    buildingEntityId: State.buildingEntityId,
                    show: Props.show,
                    hexTile: State.hexTile,
                    name: State.name,
                    supplied: State.supplied,
                    ownerEntityId: State.ownerEntityId,
                    tier: State.tier,
                    isLocalPlayerHome: Props.isLocalPlayerHome,
                    isLocalPlayerTeleport: Props.isLocalPlayerTeleport,
                    waystoneEntityId: State.waystoneEntityId,
                    waystoneHexTile: State.waystoneHexTile,
                    discovered: State.discovered);
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, ClaimState>.UpdateEventHandler))]
            private void ClaimState_OnUpdate(EventContext dbEvent, ClaimState oldValue, ClaimState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
                Setup(ClaimTechState.Get(Props.entityId));
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, ClaimLocalState>.UpdateEventHandler))]
            private void ClaimLocalState_OnUpdate(EventContext context, ClaimLocalState oldRow, ClaimLocalState newRow)
            {
                if (newRow.EntityId == Props.entityId)
                {
                    Setup(newRow);
                }
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, ClaimTechState>.RowEventHandler))]
            private void ClaimTechState_OnInsert(EventContext context, ClaimTechState row)
            {
                if (row.EntityId == Props.entityId)
                {
                    Setup(row);
                }
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, ClaimTechState>.UpdateEventHandler))]
            private void ClaimTechState_OnUpdate(EventContext context, ClaimTechState oldValue, ClaimTechState newValue) => ClaimTechState_OnInsert(context, newValue);

            [SapTarget(typeof(RemoteTableHandle<EventContext, ClaimTechState>.RowEventHandler))]
            private void ClaimTechState_OnDelete(EventContext context, ClaimTechState row)
            {
                if (row.EntityId == Props.entityId)
                {
                    Setup((ClaimTechState)null);
                }
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, WaystoneState>.RowEventHandler))]
            private void WaystoneState_OnInsertOrDelete(EventContext context, WaystoneState row)
            {
                if (row.ClaimEntityId == Props.entityId)
                {
                    RefreshDestinationWaystone(ClaimTechState.Get(Props.entityId));
                }
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, WaystoneState>.UpdateEventHandler))]
            private void WaystoneState_OnUpdate(EventContext context, WaystoneState prevRow, WaystoneState newRow)
            {
                if (prevRow.ClaimEntityId == Props.entityId || newRow.ClaimEntityId == Props.entityId)
                {
                    RefreshDestinationWaystone(ClaimTechState.Get(Props.entityId));
                }
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, KnowledgeClaimState>.UpdateEventHandler))]
            private void KnowledgeClaimState_OnUpdate(EventContext context, KnowledgeClaimState oldValue, KnowledgeClaimState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                SetupDiscovered();
            }

            [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpireSettlementState>.UpdateEventHandler))]
            private void EmpireSettlementState_OnUpdate(Global.EventContext dbEvent, Global.EmpireSettlementState oldValue, Global.EmpireSettlementState newValue)
            {
                if (newValue.BuildingEntityId != State.buildingEntityId) return;

                Setup(newValue);
            }

            [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpireState>.UpdateEventHandler))]
            private void EmpireState_OnUpdate(Global.EventContext dbEvent, Global.EmpireState oldValue, Global.EmpireState newValue)
            {
                if (newValue.EntityId != State.empireEntityId) return;

                Setup(newValue);
            }

            private void Setup(ClaimState state)
            {
                SetName(state?.CensoredName);
                SetOwnerEntityId(state == null || state.Neutral ? 0 : state.OwnerPlayerEntityId);
                SetBuildingEntityId(state?.OwnerBuildingEntityId ?? 0);
            }

            private void Setup(ClaimTechState state)
            {
                SetTier(state?.DisplayTier ?? 1);
                SetIsHomestead(state?.IsHomestead ?? false);
                RefreshDestinationWaystone(state);
            }

            private void Setup(ClaimLocalState local)
            {
                SetHexTile(local?.Location?.Coordinates ?? default);
                SetSupplied(local?.Supplies > 0);
            }

            private void RefreshDestinationWaystone(ClaimTechState research)
            {
                var destination = research?.HasResearched(DestinationWaystoneTechId) == true
                    ? SpacetimeService.conn.Db.WaystoneState.ClaimEntityId.Filter(Props.entityId).FirstOrDefault()
                    : null;

                SetWaystoneEntityId(destination?.BuildingEntityId ?? 0);
                SetWaystoneHexTile(destination?.Coordinates.Coordinates ?? default);
            }

            private void SetupDiscovered() => SetDiscovered(Discovery.AcquiredClaim(Props.entityId));

            private void Setup(Global.EmpireSettlementState state)
            {
                SetEmpireEntityId(state?.EmpireEntityId ?? 0);

                Setup(Global.EmpireState.Get(State.empireEntityId));
            }

            private void Setup(Global.EmpireState state)
            {
                SetEmpireName(state?.CensoredName);
                SetEmpireCapitalBuildingEntityId(state?.CapitalBuildingEntityId ?? 0);
                SetEmpirePrimaryColor(state?.Color1 ?? default);
                SetEmpireSecondaryColor(state?.Color2 ?? default);
            }
        }

        [RishValueType]
        public struct AbstractTrackerProps
        {
            public ulong entityId;
            public bool show;
            public bool hideHomesteads;
            public Vector2Int? tierRange;
            public bool isLocalPlayerHome;
            public bool isLocalPlayerTeleport;
        }

        [RishValueType]
        public struct AbstractTrackerState
        {
            public SmallHexTile hexTile;
            public RishString name;
            public ulong ownerEntityId;
            public bool supplied;
            public ulong buildingEntityId;
            public ulong empireEntityId;
            public ulong empireCapitalBuildingEntityId;
            public RishString empireName;
            public Color empirePrimaryColor;
            public Color empireSecondaryColor;
            public Tier tier;
            public bool isHomestead;
            public ulong waystoneEntityId;
            public SmallHexTile waystoneHexTile;
            public bool discovered;

            public bool isSettlement => empireEntityId > 0;
            public bool isCapital => buildingEntityId == empireCapitalBuildingEntityId;
            public bool hasWaystone => waystoneEntityId > 0;
        }
    }
}