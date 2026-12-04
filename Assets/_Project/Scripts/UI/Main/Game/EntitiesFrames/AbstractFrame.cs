using System;
using RishUI;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class AbstractFrame : RishElement<AbstractFrameProps, AbstractFrameState>, IMountingListener
    {
        public enum Size { Small, Medium, Large }

        void IMountingListener.ElementDidMount()
        {
            UserPrefs.UITheme.ValueChanged += SetTheme;
        }
        void IMountingListener.ElementWillUnmount()
        {
            UserPrefs.UITheme.ValueChanged -= SetTheme;
        }

        protected override Element Render()
        {
            var hasTier = Props.tier.HasValue;
            var hasRarity = Props.rarity.HasValue;
            var hasDurability = Props.durability.HasValue;
            var empty = Props.quantity.min <= 0 && !hasTier && !hasRarity && !hasDurability;

            var theme = State.darkMode ? "dark" : "light";

            var border = Image.Create(
                className: new ClassName
                {
                    "entity-border",
                    "absolute-fill",
                    empty
                        ? new ClassName
                        {
                            "themed",
                            Props.hovered ? "tint-yellow--8" : "tint-wine--1"
                        }
                        : string.Empty
                },
                spriteAddress: empty
                    ? Props.size switch
                    {
                        Size.Small => "UI/item-frame",
                        Size.Medium => "UI/creaturebuildingresource-frame",
                        Size.Large => "UI/cargo-frame",
                        _ => throw new ArgumentOutOfRangeException()
                    }
                    : Props.size switch
                    {
                        Size.Small => $"UI/item-frame-{Props.rarity}-{theme}",
                        Size.Medium => $"UI/creaturebuildingresource-frame-{Props.rarity}-{theme}",
                        Size.Large => $"UI/cargo-frame-{Props.rarity}-{theme}",
                        _ => throw new ArgumentOutOfRangeException()
                    });

            var durability = empty || Props.disabled || Props.error ? null : Props.durability;
            var maxDurability = empty || Props.disabled || Props.error ? null : Props.maxDurability;

            var overlayTop = durability ?? 0;
            var negativeOverlayTop = Mathf.Approximately(overlayTop, 0) ? 0 : 1 - 1 / overlayTop;

            var backgroundChildren = new Children
            {
                Div.Create(
                    className: new ClassName
                    {
                        "absolute-fill",
                        "justify-content-center",
                        "align-items-center"
                    },
                    children: Props.icon),
                Props.error || Props.disabled || (durability.HasValue && maxDurability.HasValue && durability.Value < maxDurability.Value)
                    ? Div.Create(
                        className: "absolute-fill",
                        children: Div.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "overflow-hidden"
                            },
                            style: new Style { top = Length.Percent(overlayTop * 100) },
                            children: new Children
                            {
                                Square.Create(
                                    className: new ClassName
                                    {
                                        "absolute-fill",
                                        Props.error
                                            ? "tint-red--50"
                                            : "tint-wine--60"
                                    },
                                    style: new Style { top = Length.Percent(negativeOverlayTop * 100) },
                                    radius: 1),
                                Props.error
                                    ? Square.Create(
                                        className: new ClassName
                                        {
                                            "absolute-fill",
                                            "tint-red"
                                        },
                                        radius: 1,
                                        outline: true)
                                    : Element.Null
                            }))
                    : Element.Null,
                empty ? Element.Null : NewGlow.Create(Props)
            };

            var background = empty
                ? Image.Create(
                    className: new ClassName
                    {
                        "entity-bg",
                        "position-absolute",
                        "align-items-center",
                        "themed",
                        "tint-wine"
                    },
                    spriteAddress: Props.size switch
                    {
                        Size.Small => "UI/item-empty",
                        Size.Medium => "UI/creaturebuildingresource-empty",
                        Size.Large => "UI/cargo-empty"
                    },
                    children: backgroundChildren)
                : Square.Create(
                    className: new ClassName
                    {
                        "entity-bg",
                        "position-absolute",
                        "align-items-center",
                        $"tint-{Props.tier ?? 0}"
                    },
                    radius: 1,
                    children: backgroundChildren);

            var tier = empty || !hasTier
                ? Element.Null
                : Div.Create(className: "position-absolute", children: TierBadge.Create(tier: Props.tier.Value));

            var badges = Badges.Create(Props);

            var quantity = !Props.quantity.IsZero || Props.quantity.IsStack
                ? HStack.Create(
                    className: new ClassName
                    {
                        "position-absolute",
                        "bottom-0",
                        "right-0",
                        "m-h1",
                        Props.quantity.Length > 4
                            ? "entity-cramped-quantity"
                            : null,
                        Props.quantity.min <= 0
                            ? "alpha-50"
                            : null
                    },
                    children: new Children
                    {
                        P.Create(
                            className: "text-white",
                            text: Props.quantity.QuantityLabel,
                            outlineClassName: new ClassName
                            {
                                "themed",
                                "text-indigo",
                                "dm-text-wine"
                            },
                            showOutline: true),
                        Props.quantity.IsStack
                            ? new Children
                            {
                                P.Create(
                                    className: new ClassName
                                    {
                                        "themed",
                                        "text-foam",
                                        "dm-text-jasmine",
                                        "mx-h1"
                                    },
                                    text: "/",
                                    outlineClassName: new ClassName
                                    {
                                        "themed",
                                        "text-indigo",
                                        "dm-text-wine"
                                    },
                                    showOutline: true),
                                P.Create(
                                    className: new ClassName
                                    {
                                        "themed",
                                        "text-foam",
                                        "dm-text-jasmine"
                                    },
                                    text: Props.quantity.StackSizeLabel,
                                    outlineClassName: new ClassName
                                    {
                                        "themed",
                                        "text-indigo",
                                        "dm-text-wine"
                                    },
                                    showOutline: true)
                            }
                            : Element.Null
                    })
                : Element.Null;

            var frame = Div.Create(
                className: new ClassName
                {
                    "entity-frame",
                    Props.size switch
                    {
                        Size.Small => "entity-frame-sm",
                        Size.Medium => "entity-frame-md",
                        Size.Large => "entity-frame-lg",
                        _ => throw new ArgumentOutOfRangeException()
                    },
                    $"entity-{Props.tier}",
                    "pointer-detection"
                },
                children: new Children
                {
                    border,
                    background,
                    tier,
                    badges,
                    quantity
                });

            // return frame;

            return Selectable.Create(
                buttonType: Props.buttonType,
                selected: Props.selected,
                content: frame,
                disabled: !Props.selectable,
                action: SappyProps.Action);
        }

        private partial class NewGlow : RishElement<AbstractFrameProps>
        {
            protected override Element Render() => Props.isNew
                ? Spritesheet.Create(
                    className: "absolute-fill",
                    spriteAddress: Props.size switch
                    {
                        Size.Small => "item-new-spritesheet",
                        Size.Medium => "creaturebuildingresource-new-spritesheet",
                        Size.Large => "cargo-new-spritesheet",
                        _ => throw new ArgumentOutOfRangeException()
                    },
                    frames: 30,
                    framesPerSecond: 60,
                    loop: true,
                    intervalDelay: 1.5f)
                : Element.Null;
        }

        private partial class Badges : RishElement<AbstractFrameProps>
        {
            protected override Element Render()
            {
                var badges = new Children();

                if ((Props.badges & EntityBadges.Locked) > 0)
                {
                    badges.Add(SmallBadge.Locked);
                }

                if (Props.size == Size.Small && Props.durability is <= 0)
                {
                    badges.Add(SmallBadge.Broken);
                }

                if ((Props.badges & EntityBadges.Sufficient) > 0)
                {
                    badges.Add(SmallBadge.Sufficient);
                }

                if ((Props.badges & EntityBadges.Insufficient) > 0)
                {
                    badges.Add(SmallBadge.Insufficient);
                }

                if ((Props.badges & EntityBadges.Unacquired) > 0)
                {
                    badges.Add(SmallBadge.Unacquired);
                }

                if ((Props.badges & EntityBadges.Equipped) > 0)
                {
                    badges.Add(SmallBadge.Create(icon: BasicIcons.User, color: SmallBadge.Color.Azure));
                }

                if ((Props.badges & EntityBadges.Favorited) > 0)
                {
                    badges.Add(SmallBadge.Favorited);
                }

                return VStack.Create(
                    gap: 1,
                    className: new ClassName
                    {
                        "entity-badges",
                        "position-absolute"
                    },
                    children: badges);
            }
        }
    }

    [RishValueType]
    public struct AbstractFrameProps
    {
        public AbstractFrame.Size size;
        public Tier? tier;
        public Rarity? rarity;
        public Element icon;
        public QuantityRange quantity;
        public int? durability;
        public int? maxDurability;
        public bool isNew;
        public EntityBadges badges;
        public bool disabled;
        public bool error;
        public bool hovered;

        public bool selectable;
        public bool selected;

        public ButtonType buttonType;

        [IgnoreComparison]
        public Action action;
    }

    [RishValueType]
    public struct AbstractFrameState
    {
        public UserPrefs.UIThemeOption theme;
        public bool darkMode => theme == UserPrefs.UIThemeOption.Dark;

        [Default]
        public static AbstractFrameState Default => new() { theme = UserPrefs.UITheme.Value };
    }
}