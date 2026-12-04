using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        [RequiresManagedContext]
        private static Tab LabelsTab => new Tab { title = "Labels", modalContent = LabelsPlayground.Create() };

        public partial class LabelsPlayground : RishElement
        {
            protected override Element Render() => VStack.Create(className: "align-items-start", gap: 4, children: new Children {
                BadgeLabel.Create(
                    badge: new SmallBadgeProps(
                        color: SmallBadge.Color.Green,
                        icon: BasicIcons.Question),
                    label: "Badge Label BackgroundFill",
                    backgroundFill: true),
                BadgeLabel.Create(
                    badge: new SmallBadgeProps(
                        color: SmallBadge.Color.Green,
                        icon: BasicIcons.Question),
                    label: "Badge Label BackgroundFill Bold",
                    backgroundFill: true, bold: true),
                BadgeLabel.Create(badge: SmallBadgeProps.Insufficient, label: "Badge Label"),
                BadgeLabel.Create(
                    badge: SmallBadgeProps.Acquired,
                    label: "Badge Label Bold",
                    bold: true),
                BadgeLabel.Create(badge: BasicIcons.Durability, label: "Badge Label Transparent"),
                BadgeLabel.Create(badge: BasicIcons.Durability, label: "Badge Label Transparent Bold", bold: true),
                BadgeLabel.Create(label: "Badge Label No Icon"),
                BadgeLabel.Create(label: "Badge Label NO Icon Bold", bold: true),
                ButtonLabel.Create(icon: BasicIcons.Hexagram, label: "Button Label (reserved to be used within buttons)")
            });
        }
    }
}