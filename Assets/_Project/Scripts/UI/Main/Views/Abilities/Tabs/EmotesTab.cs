using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class AbilitiesModal
    {
        public partial class EmotesTab : RishElement<NoProps, EmoteGroupState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.VaultState.OnUpdate += VaultState_OnUpdate;
                Setup(VaultState.Get(Player.LocalEntityId));
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.VaultState.OnUpdate -= VaultState_OnUpdate;
            }

            protected override Element Render() => VStack.Create(
                    className: "flex-grow-1",
                    gap: 2,
                    children: new Children
                    {
                        TextInput.Create(
                            displayValue: "Search",
                            displayValueIsPlaceholder: true,
                            value: State.searchString,
                            onChange: Sappy.OnSearchChanged),
                        State.children.Count > 0
                            ? GridScrollView.Create(
                                className: "flex-grow-1",
                                elementsPerRow: 2,
                                gap: 2,
                                children: State.children)
                            : Empty.Create(className: "flex-grow-1", text: "You have no abilities in this group")
                    });

            private void VaultState_OnUpdate(EventContext context, VaultState oldRow, VaultState newRow)
            {
                if (newRow.EntityId != Player.LocalEntityId) return;
                Setup(newRow);
            }

            private void Setup(VaultState state)
            {
                if (state == null) return;

                using (ManagedContext.New())
                {
                    var emotes = new RishList<(int id, string command)>();
                    foreach (var collectible in state.Collectibles)
                    {
                        if (EmoteDesc.TryGetFromCollectible(collectible.Id, out var emote))
                        {
                            emotes.Add((emote.Id, emote.CommandLine));
                        }
                    }
                    emotes.Sort((a, b) => string.CompareOrdinal(a.command, b.command));

                    var children = new Children();
                    foreach (var (id, _) in emotes)
                    {
                        children.Add(AbilityItem.Create(
                            key: (ulong)id,
                            searchString: State.searchString,
                            desc: new AbilityDesc
                            {
                                type = AbilityTypeEnum.Emote,
                                targetId = id
                            }));
                    }
                    SetChildren(children);
                }
            }

            [SapTarget]
            private void OnSearchChanged(string value)
            {
                SetSearchString(value);
                Setup(VaultState.Get(Player.LocalEntityId));
            }
        }

        [RishValueType]
        public struct EmoteGroupState
        {
            public Children children;
            public RishString searchString;
        }
    }
}