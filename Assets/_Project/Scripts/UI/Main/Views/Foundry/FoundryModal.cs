using BitCraft.Spacetime;
using RishUI;
using UnityEngine.Serialization;

namespace BitCraft.UI.Randy
{
    public partial class FoundryModal : RishElement<FoundryModalProps, FoundryModalState>, IMountingListener, IPropsListener
    {
        private const int EmpireSuppliesId = 2000000;

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += OnEmpirePlayerUpdate;
            SpacetimeService.global.Db.EmpireRankState.OnUpdate += OnEmpireRankUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= OnEmpirePlayerUpdate;
            SpacetimeService.global.Db.EmpireRankState.OnUpdate -= OnEmpireRankUpdate;
        }

        void IPropsListener.PropsDidChange()
        {
            Setup();
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            if (State.invalid)
            {
                UnityEngine.Debug.Log("Invalid");
                return Element.Null;
            }

            var isLarge = State.canCraft;

            var content = HStack.Create(
                className: "align-items-stretch",
                gap: 2,
                children: new Children
                {
                    isLarge
                        ? new Children
                        {
                            CraftingSide.Create(entityId: Props.entityId, empireEntityId: State.empireEntityId, claimEntityId: State.claimEntityId),
                            VStack.Create(
                                className: new ClassName
                                {
                                    "py-4",
                                    "align-items-center"
                                },
                                gap: 2,
                                children: new Children
                                {
                                    FlexibleRTL.Create(className: "flex-grow-1", vertical: true),
                                    Icon.Create(size: 3, symbol: BasicIcons.ArrowRight),
                                    FlexibleRTL.Create(className: "flex-grow-1", vertical: true)
                                })
                        }
                        : Element.Null,
                    QueueAndClaimSide.Create(entityId: Props.entityId, wholeScreen: !isLarge, canClaim: State.canClaim)
                });

            return InteriorModal.Create(
                entityId: Props.entityId,
                size: isLarge ? Modal.Size.XXL : Modal.Size.MD,
                title: "Empire Foundry",
                content: content);
        }

        private void Setup()
        {
            if (!BuildingState.TryGet(Props.entityId, out var building))
            {
                ResetState();
                return;
            }

            var claimEntityId = building.ClaimEntityId;

            if (!ClaimState.TryGet(claimEntityId, out var claim) || !Global.EmpireState.TryGetByCapitalBuildingEntityId(claim.OwnerBuildingEntityId, out var empire) || !Global.EmpirePlayerDataState.TryGet(Player.LocalEntityId, out var empirePlayerData) || empirePlayerData.EmpireEntityId != empire.EntityId)
            {
                ResetState();
                return;
            }

            SetEmpireEntityId(empire.EntityId);
            SetClaimEntityId(claimEntityId);
            SetupPlayerPermissions(empirePlayerData);
        }

        private void OnEmpirePlayerUpdate(Global.EventContext dbEvent, Global.EmpirePlayerDataState oldValue, Global.EmpirePlayerDataState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            if (newValue.EmpireEntityId != State.empireEntityId)
            {
                ResetState();
                return;
            }

            SetupPlayerPermissions(newValue);
        }

        private void OnEmpireRankUpdate(Global.EventContext dbEvent, Global.EmpireRankState oldValue, Global.EmpireRankState newValue)
        {
            if (newValue.EmpireEntityId != State.empireEntityId)
            {
                return;
            }

            SetupPlayerPermissions(Global.EmpirePlayerDataState.Get(Player.LocalEntityId));
        }

        private void SetupPlayerPermissions(Global.EmpirePlayerDataState empirePlayerData)
        {
            SetCanCraft(empirePlayerData?.HasPermission(Global.EmpirePermission.CraftHexiteCapsule) ?? false);
            SetCanClaim(empirePlayerData?.HasPermission(Global.EmpirePermission.CollectHexiteCapsule) ?? false);
        }
    }

    [RishValueType]
    public struct FoundryModalProps
    {
        public ulong entityId;
    }

    [RishValueType]
    public struct FoundryModalState
    {
        public ulong empireEntityId;
        public ulong claimEntityId;

        public bool canCraft;
        public bool canClaim;

        public bool invalid => empireEntityId <= 0;
    }
}