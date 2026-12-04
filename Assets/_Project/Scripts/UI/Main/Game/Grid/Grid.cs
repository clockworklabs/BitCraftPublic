using System;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class Grid : RishElement<GridProps>
    {
        public enum Alignment { Center, Left, Right }

        protected override Element Render()
        {
            var padding = $"p-h{Props.gap}";

            var children = new Children();
            foreach (var child in Props.children)
            {
                if (!child.IsValid || !child.TryGetKey(out var key)) continue;
                children.Add(Div.Create(
                    key: key,
                    className: padding,
                    children: child));
            }

            // TODO: This should simply use an HStack. We should remove OldStack and make sure all usages of Grid look correct.
            return Div.Create(
                className: new ClassName
                {
                    "flex-row",
                    "flex-wrap",
                    $"my-nh{Props.gap}",
                    Props.alignment switch
                    {
                        Alignment.Left => new ClassName
                        {
                            "justify-content-start",
                            $"ml-nh{Props.gap}",
                            $"mr-nh{new Spacer(Props.gap + 2)}"
                        },
                        Alignment.Center => new ClassName
                        {
                            "justify-content-center",
                            $"mx-nh{new Spacer(Props.gap + 2)}"
                        },
                        Alignment.Right => new ClassName
                        {
                            "justify-content-end",
                            $"ml-nh{new Spacer(Props.gap + 2)}",
                            $"mr-nh{Props.gap}"
                        },
                    }
                },
                children: children);
        }
    }

    [RishValueType]
    public struct GridProps
    {
        public Spacer gap;
        public Grid.Alignment alignment;
        public Children children;
    }
}

// TODO: This is the version using HStack.
// using RishUI;
// using Roots;
//
// namespace BitCraft.UI.Randy
// {
//     public partial class Grid : RishElement<GridProps>
//     {
//         public enum Alignment { Center, Left, Right }
//
//         protected override Element Render()
//         {
//             var childMargin = $"mb-{Props.gap}";
//
//             var children = new Children();
//             foreach (var child in Props.children)
//             {
//                 if (!child.IsValid || !child.TryGetKey(out var key))
//                 {
//                     continue;
//                 }
//                 children.Add(Div.Create(key: key, className: childMargin, children: child));
//             }
//
//             return HStack.Create(
//                 className: new ClassName
//                 {
//                     "flex-row",
//                     "flex-wrap",
//                     $"my-bnh{Props.gap}",
//                     Props.alignment switch
//                     {
//                         Alignment.Left => new ClassName
//                         {
//                             "justify-content-start",
//                         },
//                         Alignment.Center => new ClassName
//                         {
//                             "justify-content-center",
//                         },
//                         Alignment.Right => new ClassName
//                         {
//                             "justify-content-end",
//                         },
//                     }
//                 },
//                 gap: Props.gap,
//                 children: children);
//         }
//     }
//
//     [RishValueType]
//     public struct GridProps
//     {
//         public Spacer gap;
//         public Grid.Alignment alignment;
//         public Children children;
//     }
// }