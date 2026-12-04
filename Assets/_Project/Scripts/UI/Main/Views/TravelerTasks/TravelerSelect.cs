using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class TravelerTasksModal
    {
        public partial class TravelerSelect : RishElement<TravelerSelectProps, TravelerSelectState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.TravelerTaskCreditState.OnUpdate += OnTravelerTaskCreditUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.TravelerTaskCreditState.OnUpdate -= OnTravelerTaskCreditUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                SetupTotalCredits();
                SetupTravelerTiles();
            }

            void IPropsListener.PropsWillChange()
            {
            }

            protected override Element Render() => VStack.Create(
                gap: 4,
                children: new Children
                {
                    Heading.Create(credits: State.totalCredits),
                    Grid.Create(
                        gap: 3,
                        alignment: Grid.Alignment.Left,
                        children: State.travelerTiles)
                });

            private void SetupTotalCredits() => SetTotalCredits((uint)SpacetimeService.conn.Db.TravelerTaskCreditState.Iter().Sum(x => x.Credits));

            private void SetupTravelerTiles()
            {
                using (ManagedContext.New())
                {
                    var travelerTiles = new Children();
                    foreach (var npcDesc in SpacetimeService.conn.Db.NpcDesc.Iter())
                    {
                        if (npcDesc.TaskSkillCheck.Count > 0)
                        {
                            travelerTiles.Add(TravelerTile.Create(
                                                  travelerId: npcDesc.NpcType,
                                                  selectedAction: Props.selectedAction));
                        }
                    }

                    SetTravelerTiles(travelerTiles);
                }
            }

            private void OnTravelerTaskCreditUpdate(EventContext context, TravelerTaskCreditState oldRow, TravelerTaskCreditState newRow)
            {
                if (newRow.PlayerEntityId == Player.LocalEntityId)
                {
                    SetupTotalCredits();
                }
            }
        }

        [RishValueType]
        public struct TravelerSelectProps
        {
            [IgnoreComparison]
            public Action<NpcType> selectedAction;
        }

        [RishValueType]
        public struct TravelerSelectState
        {
            public uint totalCredits;
            public Children travelerTiles;
        }
    }
}