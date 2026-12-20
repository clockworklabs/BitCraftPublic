using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class ClaimRentalsTab
    {
        public partial class PlayerRentals : RishElement<PlayerRentalsProps, PlayerRentalsState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.RentState.OnInsert += OnRentInsert;
                SpacetimeService.conn.Db.RentState.OnDelete += OnRentDelete;
                SpacetimeService.conn.Db.RentState.OnUpdate += OnRentUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.RentState.OnInsert -= OnRentInsert;
                SpacetimeService.conn.Db.RentState.OnDelete -= OnRentDelete;
                SpacetimeService.conn.Db.RentState.OnUpdate -= OnRentUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                SetupRentals(SpacetimeService.conn.Db.RentState.ClaimEntityId.Filter(Props.claimEntityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => Tiles.Create(
                claimEntityId: Props.claimEntityId,
                title: $"Your Rentals ({{0}})|~{State.rentals.Count}",
                rentals: State.rentals,
                onOverlay: OnOverlay);

            private void OnOverlay(ModalOverlay content) => Props.onOverlay?.Invoke(content);

            private void OnRentInsert(EventContext dbEvent, RentState insertedValue)
            {
                if (insertedValue.ClaimEntityId != Props.claimEntityId || !ShouldBeIncluded(insertedValue)) return;

                using (ManagedContext.New())
                {
                    SetRentals(new RishList<ulong> { State.rentals, insertedValue.EntityId });
                }
            }

            private void OnRentDelete(EventContext dbEvent, RentState deletedValue)
            {
                if (deletedValue.ClaimEntityId != Props.claimEntityId || !ShouldBeIncluded(deletedValue)) return;

                using (ManagedContext.New())
                {
                    var rentals = new RishList<ulong>();
                    foreach (var entityId in State.rentals)
                    {
                        if (entityId != deletedValue.EntityId) continue;

                        rentals.Add(entityId);
                    }

                    SetRentals(rentals);
                }
            }

            private void OnRentUpdate(EventContext dbEvent, RentState oldValue, RentState newValue)
            {
                if (newValue.ClaimEntityId != Props.claimEntityId) return;

                var shouldBeIncluded = ShouldBeIncluded(newValue);
                var wasIncluded = ShouldBeIncluded(oldValue);

                if (shouldBeIncluded == wasIncluded)
                {
                    return;
                }

                using (ManagedContext.New())
                {
                    RishList<ulong> rentals;
                    if (shouldBeIncluded)
                    {
                        rentals = new RishList<ulong> { State.rentals, newValue.EntityId };
                    }
                    else
                    {
                        rentals = new RishList<ulong>();
                        foreach (var entityId in State.rentals)
                        {
                            if (entityId != newValue.EntityId) continue;

                            rentals.Add(entityId);
                        }
                    }

                    SetRentals(rentals);
                }
            }

            private void SetupRentals(IEnumerable<RentState> states)
            {
                using (ManagedContext.New())
                {
                    var rentals = new RishList<ulong>();

                    foreach (var state in states)
                    {
                        if (!ShouldBeIncluded(state)) continue;

                        rentals.Add(state.EntityId);
                    }

                    SetRentals(rentals);
                }
            }

            private static bool ShouldBeIncluded(RentState state) => state.WhiteList.Any() && state.WhiteList[0] == Player.LocalEntityId;
        }

        [RishValueType]
        public struct PlayerRentalsProps
        {
            public ulong claimEntityId;

            [IgnoreComparison]
            public Action<ModalOverlay> onOverlay;
        }

        [RishValueType]
        public struct PlayerRentalsState
        {
            public RishList<ulong> rentals;
        }
    }
}