using System.Collections.Generic;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public delegate void EmpireInspectionEvent(ulong interiorEntityId, ulong empireEntityId);

    public partial class ArbitraryEmpireModal : RishElement<NoProps, ArbitraryEmpireModalState>, IMountingListener
    {
        private static List<ArbitraryEmpireModal> Instances { get; } = new(); // TODO: Refactor this when implementing UI InputProcessor

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert += OnEmpirePlayerDataInsert;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete += OnEmpirePlayerDataDelete;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += OnEmpirePlayerDataUpdate;

            WatchtowerModal.OnEmpireInspection += On;
            ClaimModalView.OnEmpireInspection += On;
            // SiegeEngine.InspectEmpire += Inspect;

            Instances.Add(this);

            SetupLocalPlayerEmpireEntityId(Global.EmpirePlayerDataState.Get(Player.LocalEntityId));
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= OnEmpirePlayerDataUpdate;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete -= OnEmpirePlayerDataDelete;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= OnEmpirePlayerDataUpdate;

            WatchtowerModal.OnEmpireInspection -= On;
            ClaimModalView.OnEmpireInspection -= On;
            // SiegeEngine.InspectEmpire -= Inspect;

            Instances.Remove(this);
        }

        protected override Element Render() => Modal.Create(
            guid: 0xDEADBEEF + State.empireEntityId,       // Empires seem to have entityId like 2 and 14, which conflicts with existing modal guids
            size: Modal.Size.XXXL,
            title: I18N.DontLocalize(State.empireName),
            subtitle: "Empire",
            open: State.empireEntityId > 0,
            closeAction: ResetState,
            content: EmpireModal.Content.Create(
                entityId: State.empireEntityId
            ));

        private void OnEmpirePlayerDataInsert(Global.EventContext dbEvent, Global.EmpirePlayerDataState insertedValue)
        {
            if (insertedValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            SetupLocalPlayerEmpireEntityId(insertedValue);
        }

        private void OnEmpirePlayerDataDelete(Global.EventContext dbEvent, Global.EmpirePlayerDataState deletedValue)
        {
            if (deletedValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            SetupLocalPlayerEmpireEntityId(null);
        }

        private void OnEmpirePlayerDataUpdate(Global.EventContext dbEvent, Global.EmpirePlayerDataState oldValue, Global.EmpirePlayerDataState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            SetupLocalPlayerEmpireEntityId(newValue);
        }

        [SapTarget]
        private void OnLocationUpdate()
        {
            SmallHexTile otherLocation;
            if (LocationState.TryGet(State.interiorEntityId, out var locationState))
            {
                otherLocation = locationState.SmallHexTileCoordinates;
            }
            else if (MobileEntityState.TryGet(State.interiorEntityId, out var mobileEntityState))
            {
                otherLocation = mobileEntityState.Location.ParentSmallTile;
            }
            else
            {
                return;
            }

            var playerLocation = Player.Local.LocalFloatCoordinates.ParentSmallTile;

            int distance;
            if (BuildingState.TryGet(State.interiorEntityId, out var building))
            {
                distance = playerLocation.DistanceTo(building.Footprint(otherLocation));
            }
            else
            {
                distance = playerLocation.DistanceTo(otherLocation);
            }

            if (distance > 1)
            {
                ResetState();
            }
        }

        private void On(ulong interiorEntityId, ulong empireEntityId)
        {
            if (State.empireEntityId > 0)
            {
                return;
            }

            if (empireEntityId == State.localPlayerEmpireEntityId)
            {
                UIState.Open(ModalType.Empire);
                return;
            }

            SetInteriorEntityId(interiorEntityId);
            SetupEmpireState(empireEntityId);
        }

        private void SetupEmpireState(ulong entityId)
        {
            if (Global.EmpireState.TryGet(entityId, out var empireState))
            {
                SetEmpireEntityId(entityId);
                SetEmpireName(empireState.CensoredName);

                Player.Local.PlayerMoved.Add(Sappy.OnLocationUpdate);
            }
            else
            {
                SetEmpireEntityId(0);
                SetEmpireName(null);

                Player.Local.PlayerMoved.Remove(Sappy.OnLocationUpdate);
            }
        }

        private void SetupLocalPlayerEmpireEntityId(Global.EmpirePlayerDataState state) => SetLocalPlayerEmpireEntityId(state?.EmpireEntityId ?? 0);

        public static bool IsOpen()
        {
            foreach (var instance in Instances)
            {
                if (instance.State.empireEntityId > 0)
                {
                    return true;
                }
            }

            return false;
        }

        public static void Close()
        {
            foreach (var instance in Instances)
            {
                instance.ResetState();
            }
        }
    }

    [RishValueType]
    public struct ArbitraryEmpireModalState
    {
        public ulong localPlayerEmpireEntityId;

        public ulong interiorEntityId;
        public ulong empireEntityId;
        public RishString empireName;
    }
}