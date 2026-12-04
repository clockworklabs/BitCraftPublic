using System.Linq;
using BitCraft.Spacetime;
using System;
using Motion;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class Research : RishElement<ResearchProps, ResearchState>, IMountingListener, IPropsListener
    {
        public static event Action<ulong> OnResearchClosed;

        public enum NodeResearchState { Unlocked, Inaccessible, Locked, Researched }
        public enum InputState { Normal, Hovered, Selected }

        private static readonly TransitionDetails FastTweenTransition = new(new Tween { duration = 0.15f, ease = Ease.Linear });

        private static int InspectionWidth => 640 + Spacer.GetSizeInPixels(5);

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.ClaimTechState.OnUpdate += ClaimTechState_OnUpdate;
            SpacetimeService.conn.Db.ClaimState.OnUpdate += ClaimState_OnUpdate;
            SpacetimeService.conn.Db.ClaimMemberState.OnInsert += ClaimMemberState_OnInsert;
            SpacetimeService.conn.Db.ClaimMemberState.OnDelete += ClaimMemberState_OnDelete;
            SpacetimeService.conn.Db.ClaimMemberState.OnUpdate += ClaimMemberState_OnUpdate;
            SpacetimeService.conn.Db.ClaimLocalState.OnUpdate += ClaimLocalState_OnUpdate;
            SpacetimeService.conn.Db.ClaimLocalSupplySecurityThresholdState.OnUpdate += ClaimLocalSupplySecurityThresholdState_OnUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.ClaimTechState.OnUpdate -= ClaimTechState_OnUpdate;
            SpacetimeService.conn.Db.ClaimState.OnUpdate -= ClaimState_OnUpdate;
            SpacetimeService.conn.Db.ClaimMemberState.OnInsert -= ClaimMemberState_OnInsert;
            SpacetimeService.conn.Db.ClaimMemberState.OnDelete -= ClaimMemberState_OnDelete;
            SpacetimeService.conn.Db.ClaimMemberState.OnUpdate -= ClaimMemberState_OnUpdate;
            SpacetimeService.conn.Db.ClaimLocalState.OnUpdate -= ClaimLocalState_OnUpdate;
            SpacetimeService.conn.Db.ClaimLocalSupplySecurityThresholdState.OnUpdate -= ClaimLocalSupplySecurityThresholdState_OnUpdate;
            OnResearchClosed?.Invoke(Props.entityId);
        }

        void IPropsListener.PropsDidChange()
        {
            Setup(ClaimTechState.Get(Props.entityId));
            Setup(ClaimState.Get(Props.entityId));
            Setup(SpacetimeService.conn.Db.ClaimMemberState.PlayerClaim.Filter((Player.LocalEntityId, Props.entityId)).FirstOrDefault());
            Setup(ClaimLocalState.Get(Props.entityId));
            Setup(SpacetimeService.conn.Db.ClaimLocalSupplySecurityThresholdState.EntityId.Find(Props.entityId));
            SetInspectedNodeId(Props.initialInspectedNodeId);
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render() => HStack.Create(
            className: "flex-grow-1",
            children: new Children
            {
                VStack.Create(
                    className: new ClassName
                    {
                        "flex-grow-1",
                        "mt-5"
                    },
                    gap: 4,
                    children: new Children
                    {
                        Header.Create(entityId: Props.entityId, availableSupplies: State.availableSupplies, claimEntityId: Props.entityId),
                        Map.Create(
                            entityId: Props.entityId,
                            tier: State.tier,
                            inspectedNodeId: State.inspectedNodeId,
                            onInspection: Sappy.SetInspectedNodeId,
                            hasPermissions: Props.canInteract && State.hasPermissions)
                    }),
                NodeInspection.Create(
                    claimEntityId: Props.entityId,
                    claimTier: State.tier,
                    nodeId: State.inspectedNodeId,
                    availableSupplies: State.availableSupplies,
                    hasPermissions: Props.canInteract && State.hasPermissions)
            });

        [SapTarget]
        private void SetInspectedNodeId(int value)
        {
            if (value > 0 && !ClaimTechDesc.IsShownInUi(value)) value = -1;
            RishSetInspectedNodeId(value == State.inspectedNodeId ? -1 : value);
        }

        private void ClaimLocalState_OnUpdate(EventContext context, ClaimLocalState oldRow, ClaimLocalState newRow)
        {
            if (newRow.EntityId != Props.entityId) return;

            Setup(newRow);
        }

        private void ClaimLocalSupplySecurityThresholdState_OnUpdate(EventContext context, ClaimLocalSupplySecurityThresholdState oldRow, ClaimLocalSupplySecurityThresholdState newRow)
        {
            if (newRow.EntityId != Props.entityId) return;

            Setup(newRow);
        }

        private void ClaimTechState_OnUpdate(EventContext context, ClaimTechState oldRow, ClaimTechState newRow)
        {
            if (newRow.EntityId != Props.entityId) return;

            Setup(newRow);
        }

        private void ClaimState_OnUpdate(EventContext context, ClaimState oldRow, ClaimState newRow)
        {
            if (newRow.EntityId != Props.entityId) return;

            Setup(newRow);
        }

        private void ClaimMemberState_OnInsert(EventContext context, ClaimMemberState row)
        {
            if (row.ClaimEntityId != Props.entityId || row.PlayerEntityId != Player.LocalEntityId) return;

            Setup(row);
        }

        private void ClaimMemberState_OnDelete(EventContext context, ClaimMemberState row)
        {
            if (row.ClaimEntityId != Props.entityId || row.PlayerEntityId != Player.LocalEntityId) return;

            Setup((ClaimMemberState)null);
        }
        private void ClaimMemberState_OnUpdate(EventContext context, ClaimMemberState oldRow, ClaimMemberState newRow)
        {
            if (newRow.ClaimEntityId != Props.entityId || newRow.PlayerEntityId != Player.LocalEntityId) return;

            Setup(newRow);
        }

        private void Setup(ClaimTechState state) => SetTier(Mathf.Max(1, state?.Tier ?? 1));
        private void Setup(ClaimState state) => SetIsOwner(state != null && state.OwnerPlayerEntityId == Player.LocalEntityId);
        private void Setup(ClaimMemberState state) => SetIsCoOwner(state?.CoOwnerPermission ?? false);

        private void Setup(ClaimLocalState state)
        {
            const float millisToHours = 0.001f / 3600;
            var decayTicksPerHour = ParametersDesc.Values.BuildingDecayTickMillis * millisToHours;
            SetSupplies(state?.Supplies ?? 0);
            SetMaintenancePerHour((state?.Maintenance ?? 0) * decayTicksPerHour);
        }
        private void Setup(ClaimLocalSupplySecurityThresholdState state) => SetSecurityHours(state?.SupplySecurityThresholdHours ?? ParametersDesc.Values.CoOwnerTakeOwnershipSupplyTime / 3600);
    }

    [RishValueType]
    public struct ResearchProps
    {
        public ulong entityId;
        public int initialInspectedNodeId;
        public bool canInteract;
    }

    [RishValueType]
    public struct ResearchState
    {
        public Tier tier;
        public bool isOwner;
        public bool isCoOwner;
        public int supplies;
        public float maintenancePerHour;
        public int securityHours;
        public int inspectedNodeId;

        public int availableSupplies => supplies - Mathf.FloorToInt(maintenancePerHour * securityHours);

        public bool hasPermissions => isOwner || isCoOwner;
    }
}