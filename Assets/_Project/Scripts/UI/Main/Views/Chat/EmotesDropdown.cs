using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class ChatArea
    {
        public partial class EmotesDropdown : RishElement<EmotesDropdownProps, EmotesDropdownState>, IMountingListener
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

            protected override Element Render()
            {
                var options = new RishList<DropdownOption>();
                foreach (var emote in State.emotes)
                {
                    options.Add(new DropdownOption
                    {
                        label = emote.name,
                        metadata = emote.commandLine
                    });
                }

                return SmallDropdown.Create(
                    menuClassName: "emotes-selector-menu",
                    placeholderIcon: BasicIcons.Emote,
                    index: -1,
                    context: Props.context,
                    options: options,
                    buttonType: SmallButton.Type.Secondary,
                    menuSide: SmallDropdown.MenuSide.Top,
                    action: Sappy.OnSelection,
                    onOpen: SappyProps.OnOpen);
            }

            [SapTarget]
            private void OnSelection(int index) => OnSelection(State.emotes[index].commandLine);


            private void VaultState_OnUpdate(EventContext context, VaultState oldRow, VaultState newRow)
            {
                if (newRow.EntityId != Player.LocalEntityId) return;
                
                Setup(newRow);
            }

            private void Setup(VaultState state)
            {
                if (state == null) return;

                using(ManagedContext.New())
                {
                    var emotes = new RishList<EmoteData>();
                    foreach (var collectible in state.Collectibles)
                    {
                        if (EmoteDesc.TryGetFromCollectible(collectible.Id, out var emote))
                        {
                            emotes.Add(new EmoteData
                            {
                                name = emote.Name,
                                commandLine = emote.CommandLine,
                            });
                        }
                    }
                    emotes.Sort((a, b) => string.CompareOrdinal(a.commandLine, b.commandLine));
                    SetEmotes(emotes);
                }
            }

            [RishValueType]
            public struct EmoteData
            {
                public RishString name;
                public RishString commandLine;
            }
        }

        [RishValueType]
        public struct EmotesDropdownProps
        {
            public UIContext context;

            public Action<string> onSelection;
            public Action<bool> onOpen;
        }

        [RishValueType]
        public struct EmotesDropdownState
        {
            public RishList<EmotesDropdown.EmoteData> emotes;
        }
    }
}