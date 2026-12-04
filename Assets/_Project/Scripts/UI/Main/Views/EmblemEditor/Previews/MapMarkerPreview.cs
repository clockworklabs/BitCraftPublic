using BitCraft.Spacetime;
using BitCraft.UI.Randy.WorldSpace;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class EmblemEditorModal
    {
        private partial class MapMarkerPreview : RishElement<MapMarkerPreviewProps>
        {
            protected override Element Render() => Square.Create(
                className: "absolute-fill",
                radius: 3,
                children: new Children
                {
                    RTLSquare.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            "themed",
                            "tint-sand--5",
                            "m-1"
                        },
                        details: RTLDetails.Simple(),
                        children: new Children
                        {
                            Div.Create(
                                className: new ClassName
                                {
                                    "emblem-editor-map-marker-preview",
                                    "position-absolute",
                                    "left-50",
                                    "translate-x"
                                },
                                children: ClaimTrackers.CapitalTrackerContent.Create(
                                    supplied: true,
                                    primaryColor: EmpireColorDesc.Get(Props.primaryColorId).Color1,
                                    secondaryColor: EmpireColorDesc.Get(Props.secondaryColorId).Color1
                                )),
                            Props.dropdown
                        })
                });
        }

        [RishValueType]
        public struct MapMarkerPreviewProps
        {
            public int primaryColorId;
            public int secondaryColorId;
            public Element dropdown;
        }
    }
}