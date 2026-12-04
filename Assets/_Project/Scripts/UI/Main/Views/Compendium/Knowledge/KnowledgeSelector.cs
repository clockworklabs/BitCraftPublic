using System;
using System.Collections.Generic;
using BitCraft.Internationalization;
using RishUI;
using RishUI.MemoryManagement;


namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class KnowledgeSelector : RishElement<KnowledgeSelectorProps, KnowledgeSelectorState>, IPropsListener
        {
            private static readonly Dictionary<string, List<int>> KnowledgeScrollsByTag = new();

            void IPropsListener.PropsDidChange()
            {
                FilterKnowledgeScrolls();
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                return ComplexContainer.Create(
                    className: "compendium-selector",
                    content: VStack.Create(
                        className: "p-5",
                        gap: 3,
                        children: new Children
                        {
                            TextInput.Create(
                                value: State.nameFilter,
                                updateOnEveryKeystroke: true,
                                displayValue: "Search",
                                displayValueIsPlaceholder: true,
                                onChange: OnNameFilterChanged),
                            VScrollView.Create(
                                className: "compendium-knowledge-tags",
                                gap: 2,
                                children: State.knowledgeTags)
                        }),
                    borderDetails: RTLDetails.Simple());
            }


            private void SetNameFilter(string value)
            {
                SetNameFilter((RishString)value);

                FilterKnowledgeScrolls();
            }

            private void FilterKnowledgeScrolls()
            {
                if (State.nameFilter.IsEmpty)
                {
                    CreateKnowledgeTags(Props.knowledgeScrolls);
                    return;
                }

                using (ManagedContext.New())
                {
                    var filteredKnowledgeScrolls = new RishList<KnowledgeInfo>();

                    foreach (var knowledgeInfo in Props.knowledgeScrolls)
                    {
                        if (!LocalizedSearch.Matches(knowledgeInfo.name, State.nameFilter))
                        {
                            continue;
                        }

                        filteredKnowledgeScrolls.Add(knowledgeInfo);
                    }

                    CreateKnowledgeTags(filteredKnowledgeScrolls);
                }
            }

            private void CreateKnowledgeTags(RishList<KnowledgeInfo> filteredKnowledgeScrolls)
            {
                KnowledgeScrollsByTag.Clear();

                foreach (var knowledgeScroll in filteredKnowledgeScrolls)
                {
                    if (KnowledgeScrollsByTag.TryGetValue(knowledgeScroll.tag, out var knowledgeScrolls))
                    {
                        knowledgeScrolls.Add(knowledgeScroll.id);
                        continue;
                    }

                    KnowledgeScrollsByTag.Add(knowledgeScroll.tag, new List<int> { knowledgeScroll.id });
                }

                using (ManagedContext.New())
                {
                    var knowledgeTags = new Children();

                    foreach (var kvp in KnowledgeScrollsByTag)
                    {
                        knowledgeTags.Add(KnowledgeTag.Create(
                            name: kvp.Key,
                            knowledgeScrollIds: kvp.Value,
                            knowledgeScrollSelectedAction: OnKnowledgeScrollSelected));
                    }

                    SetKnowledgeTags(knowledgeTags);
                }
            }

            private void OnNameFilterChanged(string text) => SetNameFilter(text);

            private void OnKnowledgeScrollSelected(int knowledgeScrollId) => Props.knowledgeScrollSelectedAction?.Invoke(knowledgeScrollId);
        }

        [RishValueType]
        public struct KnowledgeSelectorProps
        {
            public RishList<KnowledgeInfo> knowledgeScrolls;

            [IgnoreComparison]
            public Action<int> knowledgeScrollSelectedAction;
        }

        [RishValueType]
        public struct KnowledgeSelectorState
        {
            public RishString nameFilter;
            public Children knowledgeTags;
        }
    }
}