using System;
using BitCraft.Spacetime;
using RishUI;
using Roots;


namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class KnowledgeTag : RishElement<KnowledgeTagProps, KnowledgeTagState>
        {
            protected override Element Render()
            {
                var knowledgeScrolls = new Children();

                if (State.isExpanded)
                {
                    foreach (var knowledgeScrollId in Props.knowledgeScrollIds)
                    {
                        knowledgeScrolls.Add(Div.Create(
                            style: new Style { height = 80 },
                            children: AbstractDropdown.Option.Create(
                                selected: knowledgeScrollId == State.selectedKnowledgeScrollId,
                                option: new DropdownOption
                                {
                                    index = knowledgeScrolls.Count,
                                    label = $"{KnowledgeScrollDesc.Get(knowledgeScrollId).Title}"
                                },
                                action: OnKnowledgeScrollClicked)));
                    }
                }

                return Square.Create(
                    className: new ClassName
                    {
                        "themed",
                        "tint-wine--1",
                        "mb-2"
                    },
                    radius: 2,
                    outline: true,
                    children: VStack.Create(
                        className: "p-4",
                        gap: 3,
                        children: new Children
                        {
                            HStack.Create(
                                className: new ClassName
                                {
                                    "justify-content-between",
                                    "align-items-center"
                                },
                                children: new Children
                                {
                                    H5.Create(text: Props.name),
                                    SmallButton.Create(
                                        className: "align-self-end",
                                        icon: State.isExpanded ? BasicIcons.ChevronUp : BasicIcons.ChevronDown,
                                        action: OnExpandButtonClicked)
                                }),
                            State.isExpanded ? VStack.Create(children: knowledgeScrolls) : Element.Null
                        }));
            }

            private void SetSelectedId(int value)
            {
                SetSelectedKnowledgeScrollId(value);

                Props.knowledgeScrollSelectedAction?.Invoke(value);
            }

            private void OnExpandButtonClicked() => SetIsExpanded(!State.isExpanded);

            private void OnKnowledgeScrollClicked(int index) => SetSelectedId(Props.knowledgeScrollIds[index]);
        }

        [RishValueType]
        public struct KnowledgeTagProps
        {
            public RishString name;
            public RishList<int> knowledgeScrollIds;

            [IgnoreComparison]
            public Action<int> knowledgeScrollSelectedAction;
        }

        [RishValueType]
        public struct KnowledgeTagState
        {
            public bool isExpanded;
            public int selectedKnowledgeScrollId;
        }
    }
}