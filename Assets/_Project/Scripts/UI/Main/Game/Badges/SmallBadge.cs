using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class SmallBadge : RishElement<SmallBadgeProps>
    {
        public enum Color { Transparent, Green, Yellow, Red, Azure }

        [RequiresManagedContext]
        public static Element Sufficient => Create(props: SmallBadgeProps.Sufficient);
        [RequiresManagedContext]
        public static Element Acquired => Create(props: SmallBadgeProps.Acquired);
        [RequiresManagedContext]
        public static Element Insufficient => Create(props: SmallBadgeProps.Insufficient);
        [RequiresManagedContext]
        public static Element Unacquired => Create(props: SmallBadgeProps.Unacquired);
        [RequiresManagedContext]
        public static Element Broken => Create(props: SmallBadgeProps.Broken);
        [RequiresManagedContext]
        public static Element MissingWeapon => Create(props: SmallBadgeProps.MissingWeapon);
        [RequiresManagedContext]
        public static Element MissingStamina => Create(props: SmallBadgeProps.MissingStamina);
        [RequiresManagedContext]
        public static Element Transmog => Create(props: SmallBadgeProps.Transmog);
        [RequiresManagedContext]
        public static Element Slow => Create(props: SmallBadgeProps.Slow);
        [RequiresManagedContext]
        public static Element Locked => Create(props: SmallBadgeProps.Locked);
        [RequiresManagedContext]
        public static Element Tracking => Create(props: SmallBadgeProps.Tracking);
        [RequiresManagedContext]
        public static Element Mastered => Create(props: SmallBadgeProps.Mastered);
        [RequiresManagedContext]
        public static Element Discounted => Create(props: SmallBadgeProps.Discounted);
        [RequiresManagedContext]
        public static Element Featured => Create(props: SmallBadgeProps.Featured);
        [RequiresManagedContext]
        public static Element Favorited => Create(props: SmallBadgeProps.Favorited);
        [RequiresManagedContext]
        public static Element Alert => Create(props: SmallBadgeProps.Alert);
        [RequiresManagedContext]
        public static Element TimedLocked => Create(props: SmallBadgeProps.TimedLocked);
        [RequiresManagedContext]
        public static Element Equipped => Create(props: SmallBadgeProps.Equipped);

        protected override Element Render() => Square.Create(
            radius: 1,
            className: new ClassName
            {
                "small-badge",
                "align-items-center",
                "justify-content-center",
                Props.color != Color.Transparent ? "text-white" : string.Empty,
                Props.color switch
                {
                    Color.Green => "tint-green",
                    Color.Yellow => "tint-yellow",
                    Color.Red => "tint-red",
                    Color.Azure => "tint-azure",
                    Color.Transparent => "tint-green--0"
                }
            },
            children: Icon.Create(className: "position-absolute", size: Props.color == Color.Transparent ? 2 : 1, symbol: Props.icon));
    }

    [RishValueType]
    public struct SmallBadgeProps
    {
        public RishString icon;
        public SmallBadge.Color color;

        public SmallBadgeProps(SmallBadgeProps other)
        {
            icon = other.icon;
            color = other.color;
        }

        public SmallBadgeProps(RishString icon, SmallBadge.Color color)
        {
            this.icon = icon;
            this.color = color;
        }

        public static implicit operator SmallBadgeProps(string icon) => new() { icon = icon };
        public static implicit operator SmallBadgeProps(RishString icon) => new() { icon = icon };

        public static SmallBadgeProps Sufficient => new() { icon = BasicIcons.Check, color = SmallBadge.Color.Green };
        public static SmallBadgeProps Acquired => Sufficient;
        public static SmallBadgeProps Insufficient => new() { icon = BasicIcons.Cross, color = SmallBadge.Color.Red };
        public static SmallBadgeProps Unacquired => new() { icon = BasicIcons.Question, color = SmallBadge.Color.Yellow };
        public static SmallBadgeProps Broken => new() { icon = BasicIcons.WeaponBroken, color = SmallBadge.Color.Red };
        public static SmallBadgeProps MissingWeapon => new() { icon = BasicIcons.Weapon, color = SmallBadge.Color.Red };
        public static SmallBadgeProps MissingStamina => new() { icon = BasicIcons.Stamina, color = SmallBadge.Color.Red };
        public static SmallBadgeProps Transmog => new() { icon = BasicIcons.Transmog, color = SmallBadge.Color.Azure };
        public static SmallBadgeProps Slow => new() { icon = BasicIcons.Decrease, color = SmallBadge.Color.Yellow };
        public static SmallBadgeProps Locked => new() { icon = BasicIcons.Lock, color = SmallBadge.Color.Red };
        public static SmallBadgeProps Tracking => new() { icon = BasicIcons.Pin, color = SmallBadge.Color.Azure };
        public static SmallBadgeProps Mastered => new() { icon = BasicIcons.Star, color = SmallBadge.Color.Yellow };
        public static SmallBadgeProps Discounted => new() { icon = BasicIcons.Tag, color = SmallBadge.Color.Green };
        public static SmallBadgeProps Featured => new() { icon = BasicIcons.Pentagram, color = SmallBadge.Color.Yellow };
        public static SmallBadgeProps Favorited => new() { icon = BasicIcons.Pentagram, color = SmallBadge.Color.Azure };
        public static SmallBadgeProps Alert => new() { icon = BasicIcons.Exclaim, color = SmallBadge.Color.Yellow };
        public static SmallBadgeProps TimedLocked => new() { icon = BasicIcons.Lock, color = SmallBadge.Color.Yellow };
        public static SmallBadgeProps Equipped => new() { icon = BasicIcons.User, color = SmallBadge.Color.Azure };
    }
}