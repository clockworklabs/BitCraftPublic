using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    // TODO: We should get rid of this eventually. Right now we use it in Grids because we're kinda working around some limitations in the old system and it breaks with the new layout.
    public partial class OldStack : RishElement<OldStackProps>
    {
        protected override Element Render()
        {
            var hasGap = Props.gap > 0;
            var gap = hasGap ? Gap.Create(spacer: Props.gap) : Element.Null;

            Children separator;
            if (Props.separator.IsValid)
            {
                if (hasGap)
                {
                    separator = new Children
                    {
                        gap,
                        Props.separator,
                        gap
                    };
                }
                else
                {
                    separator = Props.separator;
                }
            }
            else if (hasGap)
            {
                separator = gap;
            }
            else
            {
                separator = Children.Null;
            }

            var hasSeparator = separator.IsValid;

            Children children;
            if (hasSeparator)
            {
                children = new Children();
                foreach (var child in Props.children)
                {
                    if (!child.IsValid)
                    {
                        continue;
                    }
                    if (children.Count > 0)
                    {
                        children.Add(separator);
                    }
                    children.Add(child);
                }
            }
            else
            {
                children = Props.children;
            }

            return Stack.Create(
                attributes: Props.attributes,
                reverse: Props.reversed,
                children: children);
        }
    }

    [RishValueType]
    public struct OldStackProps
    {
        [Expand]
        public VisualAttributes attributes;
        public Stack.Direction direction;
        public bool reversed;
        public Spacer gap;
        public Element separator;
        public Children children;
    }
}