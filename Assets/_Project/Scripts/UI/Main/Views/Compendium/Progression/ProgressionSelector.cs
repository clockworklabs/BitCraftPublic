using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class ProgressionSelector : RishElement<ProgressionSelectorProps>
        {
            protected override Element Render()
            {
                var children = new Children();
                foreach (var desc in SkillDesc.Enumerator)
                {
                    if (desc.SkillCategory is not SkillCategory.Profession) continue;

                    var id = desc.Id;
                    children.Add(ProgressionListItem.Create(id: id, selected: id == Props.selectedId, onSelection: SappyProps.OnSelection));
                }

                return ComplexContainer.Create(
                    className: new ClassName
                    {
                        "compendium-selector",
                        "p-5"
                    },
                    content: VScrollView.Create(className: "flex-grow-1", gap: 1, children: children),
                    borderDetails: RTLDetails.Simple());
            }
        }

        [RishValueType]
        public struct ProgressionSelectorProps
        {
            public int selectedId;
            public Action<int> onSelection;
        }
    }
}