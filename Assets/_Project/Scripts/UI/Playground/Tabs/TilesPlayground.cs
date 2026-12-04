using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        [RequiresManagedContext]
        private static Tab TilesTab => new Tab { title = "Tiles", modalContent = TilesPlayground.Create() };

        public partial class TilesPlayground : RishElement
        {
            protected override Element Render() => VStack.Create(gap: 4, children: new Children {
                HStack.Create(className: "align-items-center", gap: 2, children: new Children
                {
                    SmallTile.Create(icon: SimplifiedIcons.Construction),
                    SmallTile.Create(icon: SimplifiedIcons.Construction, badge: SmallBadgeProps.Alert),
                    SmallTile.Create(selected: true, icon: SimplifiedIcons.Construction, badge: SmallBadgeProps.Alert),
                    SmallTile.Create(disabled: true, icon: SimplifiedIcons.Construction, badge: SmallBadgeProps.Alert)
                }),
                HStack.Create(className: "align-items-center", gap: 2, children: new Children
                {
                    MediumTile.Create(
                        icon: SimplifiedIcons.Construction,
                        title: "Title",
                        body: "Body"),
                    MediumTile.Create(
                        icon: SimplifiedIcons.Construction,
                        title: "Title",
                        body: "Body",
                        badge: SmallBadgeProps.Alert),
                    MediumTile.Create(
                        selected: true,
                        icon: SimplifiedIcons.Construction,
                        title: "Title",
                        body: "Body",
                        badge: SmallBadgeProps.Alert),
                    MediumTile.Create(
                        disabled: true,
                        icon: SimplifiedIcons.Construction,
                        title: "Title",
                        body: "Body",
                        badge: SmallBadgeProps.Alert)

                }),
                HStack.Create(className: "align-items-center", gap: 2, children: new Children
                {
                    LargeTile.Create(
                        children: new Children
                        {
                            Icon.Create(
                                size: 6,
                                symbol: SimplifiedIcons.Construction),
                            H6.Create(text: "Title"),
                            P.Create(text: "Body")
                        }),
                    LargeTile.Create(
                        children: new Children
                        {
                            Icon.Create(
                                size: 6,
                                symbol: SimplifiedIcons.Construction),
                            H6.Create(text: "Title"),
                            P.Create(text: "Body")
                        },
                        badge: SmallBadgeProps.Alert),
                    LargeTile.Create(
                        selected: true,
                        children: new Children
                        {
                            Icon.Create(
                                size: 6,
                                symbol: SimplifiedIcons.Construction),
                            H6.Create(text: "Title"),
                            P.Create(text: "Body")
                        },
                        badge: SmallBadgeProps.Alert),
                    LargeTile.Create(
                        disabled: true,
                        children: new Children
                        {
                            Icon.Create(
                                size: 6,
                                symbol: SimplifiedIcons.Construction),
                            H6.Create(text: "Title"),
                            P.Create(text: "Body")
                        },
                        badge: SmallBadgeProps.Alert)
                })
            });
        }
    }
}