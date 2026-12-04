using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class CharacterEquipmentTab
    {
        public partial class PresetPreviews : RishElement<PresetPreviewsProps>
        {
            protected override Element Render()
            {
                var children = new Children();
                for (int i = 0, n = Props.count; i <= n; i++)
                {
                    children.Add(PresetPreview.Create(
                        key: (ulong)i,
                        entityId: Props.entityId,
                        index: i,
                        isEquipped: i == Props.equippedIndex,
                        inspectedIndex: Props.index));
                }

                return Div.Create(
                    className: new ClassName
                    {
                        "equipment-preset-preview",
                        "position-absolute",
                        "pointer-ignore"
                    },
                    children: children);
            }
        }

        [RishValueType]
        public struct PresetPreviewsProps
        {
            public ulong entityId;
            public int index;
            public int count;
            public int equippedIndex;
        }
    }
}