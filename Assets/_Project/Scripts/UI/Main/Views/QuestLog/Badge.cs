using System;
using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class QuestLogModal
    {
        public partial class Badge : RishElement<BadgeProps>
        {
            protected override Element Render()
            {
                return Div.Create(
                    className: new ClassName { "position-absolute", "questlog-badge" },
                    children: Props.questState switch
                    {
                        _ when Props.questState == QuestStatus.Tracked || (Props.isRecommended && Props.isTracked)
                            => BadgeLabel.Create(label: "Tracked", backgroundFill: true,
                                badge: new SmallBadgeProps(icon: BasicIcons.Star, color: SmallBadge.Color.Yellow)),
                        _ when Props.isRecommended => BadgeLabel.Create(label: "Recommended", backgroundFill: true,
                            badge: new SmallBadgeProps(icon: BasicIcons.Pentagram, color: SmallBadge.Color.Yellow)),
                        QuestStatus.Locked => SmallBadge.Create(icon: BasicIcons.Lock, color: SmallBadge.Color.Red),
                        QuestStatus.NotStarted => Props.isSecret ? BadgeLabel.Create(label: "Secret", backgroundFill: true,
                            badge: new SmallBadgeProps(icon: BasicIcons.Gem, color: SmallBadge.Color.Azure)) : Element.Null,
                        QuestStatus.Untracked => Element.Null,
                        QuestStatus.TurnIn => BadgeLabel.Create(label: "Ready to Turn In", backgroundFill: true,
                            badge: new SmallBadgeProps(icon: BasicIcons.Hexcoin, color: SmallBadge.Color.Green)),
                        QuestStatus.Completed => SmallBadge.Create(icon: BasicIcons.Check, color: SmallBadge.Color.Green),
                        _ => throw new ArgumentOutOfRangeException()
                    });
            }
        }

        [RishValueType]
        public struct BadgeProps
        {
            public QuestStatus questState;
            public bool isSecret;
            public bool isRecommended;
            public bool isTracked;
        }
    }
}