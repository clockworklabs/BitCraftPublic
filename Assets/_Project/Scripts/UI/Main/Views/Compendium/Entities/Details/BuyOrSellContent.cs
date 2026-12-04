using System.Collections.Generic;
using System.Text;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class BuyOrSellContent : RishElement<BuyOrSellContentProps, BuyOrSellContentState>, IPropsListener
        {
            private static readonly HashSet<NpcType> TravelerTypes = new();

            void IPropsListener.PropsDidChange()
            {
                if (Props.travelerTradeOrderIds.Count > 0)
                {
                    InitState();
                }
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => EntityDetailPanel.Create(
                title: Props.title,
                children: P.Create(
                    className: new ClassName
                    {
                        "themed",
                        "azure",
                        "text-center"
                    },
                    text: Props.travelerTradeOrderIds.Count > 0
                        ? $"{Props.text} {State.travelersText}"
                        : NotDiscoveredYetText,
                    enableRichText: true));

            private void InitState()
            {
                TravelerTypes.Clear();

                foreach (var travelerTradeOrderId in Props.travelerTradeOrderIds)
                {
                    TravelerTypes.Add(SpacetimeService.conn.Db.TravelerTradeOrderDesc.Id.Find(travelerTradeOrderId).Traveler);
                }

                string str = "";
                foreach (var travelerType in TravelerTypes)
                {
                    var npcDesc = NpcDesc.Get(travelerType);

                    if (str.Length != 0)
                    {
                        str = $"{str} or ";
                    }

                    str = $"{str}<style=highlight><style=inline-icon-2>{I18N.DontLocalize(npcDesc.IconAddress)}</style> {npcDesc.Name}</style>";
                }

                str = $"{str}.";

                SetTravelersText(str);
            }
        }

        [RishValueType]
        public struct BuyOrSellContentProps
        {
            public RishString title;
            public RishString text;
            public RishList<int> travelerTradeOrderIds;
        }

        [RishValueType]
        public struct BuyOrSellContentState
        {
            public RishString travelersText;
        }
    }
}