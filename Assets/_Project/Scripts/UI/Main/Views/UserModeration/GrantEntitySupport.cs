#if !BITCRAFT_PRODUCTION
using System;
using BitCraft.Cheats;
using BitCraft.Spacetime;
using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class UserModerationModal
    {
        public partial class GrantEntitySupport : RishElement<GrantEntitySupportProps, GrantEntitySupportState>
        {
            protected override Element Render()
            {
                var filter = State.filter.IsEmpty ? null : State.filter.ToLowerInvariant();
                var filtered = !string.IsNullOrWhiteSpace(filter);

                var allIds = new RishList<int>();
                switch (Props.type)
                {
                    case EntityType.Item:
                        foreach (var desc in ItemDesc.Enumerator)
                        {
                            if (desc.ItemListId != 0 || filtered && !desc.Name.ToLowerInvariant().Contains(filter))
                            {
                                continue;
                            }

                            allIds.Add(desc.Id);
                        }
                        break;
                    case EntityType.Cargo:
                        foreach (var desc in CargoDesc.Enumerator)
                        {
                            if (filtered && !desc.Name.ToLowerInvariant().Contains(filter))
                            {
                                continue;
                            }

                            allIds.Add(desc.Id);
                        }
                        break;
                    case EntityType.Collectible:
                        foreach (var desc in CollectibleDesc.Enumerator)
                        {
                            if (filtered && !desc.Name.ToLowerInvariant().Contains(filter))
                            {
                                continue;
                            }

                            allIds.Add(desc.Id);
                        }
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }

                var allEntries = new Children();
                foreach (var id in allIds)
                {
                    allEntries.Add(UserModerationEntity.Create(
                        type: Props.type,
                        id: id,
                        quantity: State.count,
                        selected: id == State.selectedId,
                        action: SetSelectedId));
                }

                return VStack.Create(
                    className: "flex-grow-1",
                    gap: 1,
                    children: new Children
                    {
                        HStack.Create(
                            className: "align-items-center",
                            children: new Children
                            {
                                H6.Create(text: "Filter by name: "),
                                TextInput.Create(
                                    className: "flex-grow-1",
                                    value: State.filter,
                                    updateOnEveryKeystroke: true,
                                    onChange: SetFilter)
                            }),
                        Props.hasCount
                            ? HStack.Create(
                                className: "align-items-center",
                                children: new Children
                                {
                                    H6.Create(text: "Count: "),
                                    NumericInput.Create(
                                        className: "flex-grow-1",
                                        value: State.count,
                                        step: 1,
                                        onChange: SetCount)
                                })
                            : Element.Null,
                        EntitiesScrollView.Create(
                            className: new ClassName
                            {
                                "my-1",
                                "flex-grow-1"
                            },
                            gap: 1,
                            centered: true,
                            small: Props.type == EntityType.Item ? allEntries : Children.Null,
                            smallPerRow: 16,
                            large: Props.type == EntityType.Cargo ? allEntries : Children.Null,
                            largePerRow: 8,
                            medium: Props.type == EntityType.Collectible ? allEntries : Children.Null,
                            mediumPerRow: 10),
                        SmallButton.Create(
                            label: "Grant Item",
                            disabled: Props.invalid || State.selectedId <= 0,
                            irreversible: true,
                            action: GrantItem)
                    });
            }

            private void GrantItem()
            {
                switch (Props.type)
                {
                    case EntityType.Item:
                        CheatCommands.GrantItem(Props.userEntityId, State.selectedId, State.count);
                        break;
                    case EntityType.Cargo:
                        CheatCommands.GrantCargo(Props.userEntityId, State.selectedId);
                        break;
                    case EntityType.Collectible:
                        CheatCommands.ToggleCollectible(Props.userEntityId, State.selectedId);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }

            private void SetSelectedId(int v) => RishSetSelectedId(v == State.selectedId ? -1 : v);

            private void SetFilter(string v) => SetFilter((RishString)v);
        }

        [RishValueType]
        public struct GrantEntitySupportProps
        {
            private UserModerationModalState state;
            public EntityType type;
            public bool hasCount;

            public ulong userEntityId => state.userEntityId;
            public bool invalid => state.invalid;

            public GrantEntitySupportProps(UserModerationModalState state)
            {
                this.state = state;
                type = default;
                hasCount = false;
            }
        }

        [RishValueType]
        public struct GrantEntitySupportState
        {
            public RishString filter;
            public int count;
            public int selectedId;

            [Default]
            private static GrantEntitySupportState Default => new()
            {
                count = 1
            };
        }
    }
}
#endif