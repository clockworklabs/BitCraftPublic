using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class KeyBadge : RishElement<KeyBadgeProps>
    {
        protected override Element Render() => Square.Create(
            radius: 1,
            className: new ClassName
            {
                "key-badge",
                "align-items-center",
                "justify-content-center",
                "px-1",
                "themed",
                "text-paper",
                "tint-azure"
            },
            children: H5.Create(text: Props.keyCode switch
            {
                KeyCode.LeftAlt => "Alt",
                KeyCode.RightAlt => "Alt",
                KeyCode.LeftControl => "Ctrl",
                KeyCode.RightControl => "Ctrl",
                KeyCode.LeftShift => "Shift",
                KeyCode.RightShift => "Shift",
                KeyCode.Space => "Space",
                KeyCode.Escape => "Esc",
                _ => Props.keyCode.ToString()
            }));
    }

    [RishValueType]
    public struct KeyBadgeProps
    {
        public KeyCode keyCode;
    }
}