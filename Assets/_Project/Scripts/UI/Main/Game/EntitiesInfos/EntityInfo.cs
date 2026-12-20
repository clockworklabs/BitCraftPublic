using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class EntityInfo : RishElement<EntityInfoProps, EntityInfoState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            TooltipsInteractability.OnInteractability.Add(Sappy.SetInteracting);
        }
        void IMountingListener.ElementWillUnmount()
        {
            TooltipsInteractability.OnInteractability.Remove(Sappy.SetInteracting);
        }

        protected override Element Render() => VStack.Create(
            className: new ClassName
            {
                "themed",
                "text-azure",
                "align-items-center"
            },
            gap: 2,
            children: new Children
            {
                Props.showHeader
                    ? new Children
                    {
                        Props.tier > 0 || Props.compendiumButton.IsValid || Props.hyperlinkButton.IsValid
                            ? HStack.Create(
                                className: new ClassName
                                {
                                    "align-self-stretch",
                                    "align-items-center",
                                    "btn-small"
                                },
                                gap: 2,
                                children: new Children
                                {
                                    State.interacting ? Props.hyperlinkButton : Element.Null,
                                    FlexibleRTL.Create(className: "flex-grow-1"),
                                    Props.tier > 0
                                        ? new Children
                                        {
                                            H5.Create(className: $"text-{Props.tier}", text: TierFormat.LongName(Props.tier)),
                                            FlexibleRTL.Create(className: "flex-grow-1")
                                        }
                                        : Element.Null,
                                    State.interacting ? Props.compendiumButton : Element.Null
                                })
                            : Element.Null,
                        Props.frame,
                        Props.title.IsEmpty ? Element.Null : H4.Create(className: "text-center", text: Props.title),
                        Props.rarity > 0 ? H6.Create(className: $"text-{Props.rarity}", text: RarityFormat.Default(Props.rarity)) : Element.Null,
                        Props.type.IsEmpty ? Element.Null : P.Create(className: "text-center", text: Props.type)
                    }
                    : Element.Null,
                Props.children.IsValid ? Content.Create(Props) : Element.Null,
                Props.showActions
                    ? VStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            RTL.Create(size: RTL.Size.S400, details: 2),
                            HStack.Create(
                                className: "justify-content-center",
                                gap: 4,
                                children: new Children
                                {
                                    Props.primaryAction.IsEmpty
                                        ? Element.Null
                                        : BadgeLabel.Create(badge: BasicIcons.LeftClick, label: Props.primaryAction, bold: true),
                                    BadgeLabel.Create(badge: BasicIcons.RightClick, label: "Options", bold: true)
                                })
                        })
                    : Element.Null,
                Props.hideOpenInCompendium
                    ? Element.Null
                    : VStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            !Props.showActions ? RTL.Create(size: RTL.Size.S400, details: 2) : Element.Null,
                            P.Create(text: $"<style=icon>{{0}}</style> + <style=icon>{{1}}</style> Open in Compendium|~{BasicIcons.KeyAlt}|~{BasicIcons.LeftClick}", enableRichText: true)
                        }
                    )
            });

        [SapTarget]
        private void SetInteracting(bool value) => RishSetInteracting(value);

        private partial class Content : RishElement<EntityInfoProps>
        {
            protected override Element Render()
            {
                if (!Props.children.IsValid)
                {
                    return Element.Null;
                }

                var children = new Children
                {
                    RTL.Create(size: RTL.Size.S400, details: 2)
                };
                foreach (var element in Props.children)
                {
                    if (!element.IsValid)
                    {
                        continue;
                    }

                    if (children.Count > 1)
                    {
                        children.Add(RTL.Create(size: RTL.Size.S400, details: 3));
                    }

                    children.Add(element);
                }

                return VStack.Create(
                    gap: 2,
                    className: "align-self-stretch",
                    children: children);
            }
        }
    }

    [RishValueType]
    public struct EntityInfoProps
    {
        public Tier tier;
        public Element frame;
        public RishString title;
        public Rarity rarity;
        public RishString type;
        public bool showHeader;
        public bool showActions;
        public RishString primaryAction;
        public bool hideOpenInCompendium;
        public Element compendiumButton;
        public Element hyperlinkButton;
        public Children children;
    }

    [RishValueType]
    public struct EntityInfoState
    {
        public bool interacting;

        [Default]
        private static EntityInfoState Default => new() { interacting = TooltipsInteractability.Interacting };
    }
}