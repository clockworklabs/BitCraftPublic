using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ClaimStatusTab
    {
        public partial class Authorization : RishElement<AuthorizationProps>
        {
            protected override Element Render() => HStack.Create(
                gap: 2,
                className: new ClassName
                {
                    "w-100",
                    "align-items-center"
                },
                children: new Children
                {
                    BadgeLabel.Create(badge: Props.icon, label: Props.label),
                    FlexibleRTL.Create(className: "flex-grow-1"),
                    Props.hasPermission ? SmallBadge.Sufficient : SmallBadge.Insufficient
                });
        }

        [RishValueType]
        public struct AuthorizationProps
        {
            public RishString icon;
            public RishString label;
            public bool hasPermission;
        }
    }
}