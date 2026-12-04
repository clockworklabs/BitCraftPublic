using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        [RequiresManagedContext]
        private static Tab ExpandableViewsTab => new Tab { title = "Expandable Views", modalContent = ExpandableViewsPlayground.Create() };

        public partial class ExpandableViewsPlayground : RishElement
        {
            protected override Element Render() => LargeExpandableView.Create(
                name: "Group",
                description: "Typography Examples",
                metadata: BadgeLabel.Create(badge: SmallBadgeProps.Mastered, label: "Metadata"),
                buttons: new Children
                {
                    SmallButton.Create(
                        action: TestButton1,
                        icon: BasicIcons.Box,
                        type: SmallButton.Type.Secondary),
                    SmallButton.Create(
                        action: TestButton2,
                        icon: BasicIcons.Pencil,
                        type: SmallButton.Type.Secondary)
                },
                content: VStack.Create(
                    gap: 2,
                    children: new Children
                    {
                        SmallExpandableView.Create(
                            name: "H1 & H2",
                            description: "Large Headings",
                            children: new Children
                            {
                                H1.Create(text: "h1. Header"),
                                H2.Create(text: "h2. Header")
                            }),
                        SmallExpandableView.Create(
                            name: "H3 & H4",
                            description: "Medium Headings",
                            children: new Children
                            {
                                H3.Create(text: "h3. Header"),
                                H4.Create(text: "h4. Header")
                            }),
                        SmallExpandableView.Create(
                            name: "H5 & H6",
                            description: "Small Headings",
                            children: new Children
                            {
                                H5.Create(text: "h5. Header"),
                                H6.Create(text: "h6. Header")
                            }),
                        SmallExpandableView.Create(
                            name: "Body/Paragraph",
                            metadata: new Children
                            {
                                BadgeLabel.Create(badge: SmallBadgeProps.Favorited, label: "Data 1"),
                                BadgeLabel.Create(badge: SmallBadgeProps.Unacquired, label: "Data 2")
                            },
                            children: P.Create(text: LoremIpsum))
                    }));

            private static void TestButton1() => UnityEngine.Debug.Log("Button 1");
            private static void TestButton2() => UnityEngine.Debug.Log("Button 2");
        }
    }
}