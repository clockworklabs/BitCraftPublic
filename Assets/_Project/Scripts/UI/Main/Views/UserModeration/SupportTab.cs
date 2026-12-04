#if !BITCRAFT_PRODUCTION
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class UserModerationModal
    {
        public partial class SupportTab : RishElement<UserModerationModalState, SupportTabState>
        {
            public enum SupportActions { Restore, Teleport, GrantItem, GrantCargo, GrantCollectible, Count }

            protected override Element Render()
            {
                var actions = new RishList<DropdownOption>();
                for (int i = 0, n = (int)SupportActions.Count; i < n; i++)
                {
                    var action = (SupportActions)i;
                    actions.Add(new DropdownOption
                    {
                        label = $"{action}"
                    });
                }

                return VStack.Create(
                    className: "flex-grow-1",
                    gap: 1,
                    children: new Children
                    {
                        Dropdown.Create(
                            options: actions,
                            index: State.selectedActionIndex,
                            placeholder: "Support Action",
                            action: SetSelectedActionIndex),
                        State.selectedAction switch
                        {
                            SupportActions.Restore => RestoreSupport.Create(Props),
                            SupportActions.Teleport => TeleportSupport.Create(Props),
                            SupportActions.GrantItem => GrantEntitySupport.Create(new GrantEntitySupportProps(Props)
                            {
                                type = EntityType.Item,
                                hasCount = true
                            }),
                            SupportActions.GrantCargo => GrantEntitySupport.Create(new GrantEntitySupportProps(Props)
                            {
                                type = EntityType.Cargo
                            }),
                            SupportActions.GrantCollectible => GrantEntitySupport.Create(new GrantEntitySupportProps(Props)
                            {
                                type = EntityType.Collectible
                            })
                        }
                    });
            }
        }

        [RishValueType]
        public struct SupportTabState
        {
            public int selectedActionIndex;

            // [Default]
            // public static SupportTabState Default => new() { selectedActionIndex = -1 };

            public SupportTab.SupportActions selectedAction => (SupportTab.SupportActions)selectedActionIndex;
        }
    }
}
#endif