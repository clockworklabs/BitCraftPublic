using RishUI;
using Roots;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class ClaimTrackers
    {
        public partial class WaystoneBadge : RishElement<WaystoneBadgeProps>
        {
            protected override Element Render() => Div.Create(
                className: new ClassName
                {
                    "waystone-badge",
                    "position-absolute"
                },
                children: CircleBadge.Create(type: Props.activated ? CircleBadge.Type.WaystoneActivated : CircleBadge.Type.WaystoneUnactivated));
        }

        [RishValueType]
        public struct WaystoneBadgeProps
        {
            public bool activated;
        }
    }
}