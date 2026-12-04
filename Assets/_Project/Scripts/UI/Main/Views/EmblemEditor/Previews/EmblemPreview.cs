using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class EmblemEditorModal
    {
        private partial class EmblemPreview : RishElement<EmblemPreviewProps>
        {
            protected override Element Render() => Square.Create(
                className: "absolute-fill",
                radius: 3,
                color: EmpireColorDesc.Get(Props.secondaryColorId).Color2,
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
                        children: new Children { Props.dropdown }),
                    AbstractEmpireEmblem.Create(
                        containerClassName: new ClassName
                        {
                            "emblem-editor-emblem-preview",
                            "position-absolute",
                            "left-50",
                            "translate-x",
                        },
                        emblemClassName: "absolute-fill",
                        iconId: Props.iconId,
                        shapeId: Props.shapeId,
                        primaryColorId: Props.primaryColorId,
                        secondaryColorId: Props.secondaryColorId)
                });
        }

        [RishValueType]
        public struct EmblemPreviewProps
        {
            public int iconId;
            public int shapeId;
            public int primaryColorId;
            public int secondaryColorId;
            public Element dropdown;
        }
    }
}