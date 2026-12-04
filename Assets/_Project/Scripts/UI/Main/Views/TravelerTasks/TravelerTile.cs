using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class TravelerTasksModal
    {
        public partial class TravelerTile : RishElement<TravelerTileProps, TravelerTileState>, IMountingListener, IPropsListener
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
                Setup(SpacetimeService.conn.Db.NpcDesc.NpcType.Find(Props.travelerId));
                Setup(SpacetimeService.conn.Db.TravelerTaskCreditState.PlayerAndTravelerId.Filter((Player.LocalEntityId, Props.travelerId)).FirstOrDefault());
            }

            void IPropsListener.PropsWillChange()
            {
            }

            protected override Element Render() => Div.Create(
                className: "traveler-tile",
                children: LargeTile.Create(
                    children: new Children
                    {
                        Icon.Create(
                            size: 7,
                            symbol: State.icon),
                        H5.Create(text: State.name),
                        Square.Create(
                            className: new ClassName
                            {
                                "p-2",
                                "themed",
                                State.credits > 0 ? "tint-azure--1" : "tint-red--1",
                                State.credits > 0 ? "dm-tint-paper--05" : null
                            },
                            radius: 2,
                            children: IconLabel.Create(
                                className: new ClassName { "themed", State.credits > 0 ? "text-azure" : "text-red" },
                                icon: SimplifiedIcons.Tutorials,
                                label: State.credits.ToString(),
                                bolded: true))
                    },
                    action: Sappy.OnSelected));

            private void Setup(NpcDesc npcDesc)
            {
                SetName(npcDesc.Name);
                SetIcon(npcDesc.IconAddress);
            }

            private void Setup(TravelerTaskCreditState state) => SetCredits(state.Credits);

            [SapTarget]
            private void OnSelected() => Props.selectedAction?.Invoke((NpcType)Props.travelerId);

            private void OnTravelerTaskCreditUpdate(EventContext context, TravelerTaskCreditState oldRow, TravelerTaskCreditState newRow)
            {
                if (newRow.PlayerEntityId == Player.LocalEntityId && newRow.TravelerId == Props.travelerId)
                {
                    SetCredits(newRow.Credits);
                }
            }
        }

        [RishValueType]
        public struct TravelerTileProps
        {
            public int travelerId;

            [IgnoreComparison]
            public Action<NpcType> selectedAction;
        }

        [RishValueType]
        public struct TravelerTileState
        {
            public RishString name;
            public RishString icon;
            public uint credits;
        }
    }
}