using System;

namespace BitCraft.UI.Randy
{
    public static class TooltipExtensions
    {
        public static TooltipAnchor Flip(this TooltipAnchor anchor) => anchor switch
        {
            TooltipAnchor.Top => TooltipAnchor.Bottom,
            TooltipAnchor.RightTop => TooltipAnchor.LeftTop,
            TooltipAnchor.RightMiddle => TooltipAnchor.LeftMiddle,
            TooltipAnchor.RightBottom => TooltipAnchor.LeftBottom,
            TooltipAnchor.Bottom => TooltipAnchor.Top,
            TooltipAnchor.LeftBottom => TooltipAnchor.RightBottom,
            TooltipAnchor.LeftMiddle => TooltipAnchor.RightMiddle,
            TooltipAnchor.LeftTop => TooltipAnchor.RightTop,
        };
    }
}