using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class KnowledgeScreen : RishElement<KnowledgeScreenProps, KnowledgeScreenState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.KnowledgeLoreState.OnUpdate += KnowledgeLoreState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.KnowledgeLoreState.OnUpdate -= KnowledgeLoreState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                SetSelectedKnowledgeScrollId(Props.initialSelectedEntityId);
                LoadKnowledgeScrolls();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => HStack.Create(
                className: "flex-grow-1",
                gap: 3,
                children: new Children
                {
                    KnowledgeSelector.Create(
                        knowledgeScrolls: State.knowledgeScrolls,
                        knowledgeScrollSelectedAction: SetSelectedKnowledgeScrollId),
                    State.selectedKnowledgeScrollId != 0
                        ? KnowledgeDetails.Create(
                            key: (ulong)State.selectedKnowledgeScrollId,
                            id: State.selectedKnowledgeScrollId)
                        : Element.Null
                });

            private void LoadKnowledgeScrolls()
            {
                if (Props.initialSelectedEntityId != 0)
                {
                    SpacetimeService.conn.Reducers.DiscoverScroll(Props.initialSelectedEntityId);
                }
                using (ManagedContext.New())
                {
                    var knowledgeScrolls = new RishList<KnowledgeInfo>();

                    foreach (var knowledgeEntry in KnowledgeLoreState.Get(Player.LocalEntityId).Entries)
                    {
                        if (knowledgeEntry.State == KnowledgeState.Unknown)
                        {
                            continue;
                        }

                        var knowledgeScrollDesc = KnowledgeScrollDesc.Get(knowledgeEntry.Id);
                        if (knowledgeScrollDesc == null)
                        {
                            continue;
                        }

                        knowledgeScrolls.Add(new KnowledgeInfo
                        {
                            id = knowledgeEntry.Id,
                            name = knowledgeScrollDesc.Title,
                            tag = !string.IsNullOrWhiteSpace(knowledgeScrollDesc.Tag)
                                ? knowledgeScrollDesc.Tag
                                : "Miscellaneous"
                        });
                    }

                    foreach (var defaultKnowledgeScroll in KnowledgeScrollDesc.DefaultKnowledge)
                    {
                        knowledgeScrolls.Add(new KnowledgeInfo
                        {
                            id = defaultKnowledgeScroll.ItemId,
                            name = defaultKnowledgeScroll.Title,
                            tag = !string.IsNullOrWhiteSpace(defaultKnowledgeScroll.Tag)
                                ? defaultKnowledgeScroll.Tag
                                : "Miscellaneous"
                        });
                    }

                    SetKnowledgeScrolls(knowledgeScrolls);
                }
            }

            private void KnowledgeLoreState_OnUpdate(EventContext dbEvent, KnowledgeLoreState oldValue, KnowledgeLoreState newValue)
            {
                if (newValue.EntityId == Player.LocalEntityId)
                {
                    LoadKnowledgeScrolls();
                }
            }
        }

        [RishValueType]
        public struct KnowledgeScreenProps
        {
            public int initialSelectedEntityId;
        }

        [RishValueType]
        public struct KnowledgeScreenState
        {
            public RishList<KnowledgeInfo> knowledgeScrolls;
            public int selectedKnowledgeScrollId;
        }
    }
}