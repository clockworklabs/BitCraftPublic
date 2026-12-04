using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class EmblemEditorModal
    {
        private partial class Preview : RishElement<PreviewProps, PreviewState>
        {
            protected override Element Render()
            {
                var dropdown = Dropdown.Create(
                    className: new ClassName
                    {
                        "emblem-editor-dropdown",
                        "position-absolute"
                    },
                    index: State.dropdownIndex,
                    options: new RishList<DropdownOption>
                    {
                        "Emblem Preview",
                        // "Flag Preview",
                        "Map Marker Preview"
                    },
                    action: SetDropdownIndex);

                return Roots.Div.Create(
                    className: "emblem-editor-preview",
                    children: State.dropdownIndex switch
                    {
                        0 => EmblemPreview.Create(
                            iconId: Props.iconId,
                            shapeId: Props.shapeId,
                            primaryColorId: Props.primaryColorId,
                            secondaryColorId: Props.secondaryColorId,
                            dropdown: dropdown),
                        _ => MapMarkerPreview.Create(
                            primaryColorId: Props.primaryColorId,
                            secondaryColorId: Props.secondaryColorId,
                            dropdown: dropdown),
                    });
            }
        }

        [RishValueType]
        public struct PreviewProps
        {
            public int iconId;
            public int shapeId;
            public int primaryColorId;
            public int secondaryColorId;
        }

        [RishValueType]
        public struct PreviewState
        {
            public int dropdownIndex;
        }
    }
}