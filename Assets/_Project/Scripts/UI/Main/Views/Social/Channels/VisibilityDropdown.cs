using System;
using System.Linq;
using BitCraft.Global;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal
    {
        public partial class VisibilityDropdown : RishElement<VisibilityDropdownProps>
        {
            private static ChatChannelVisibility[] AllOptions { get; }

            static VisibilityDropdown()
            {
                AllOptions = Enum.GetValues(typeof(ChatChannelVisibility)).Cast<ChatChannelVisibility>().ToArray();
            }

            protected override Element Render()
            {
                var options = new RishList<DropdownOption>();
                foreach (var visibility in AllOptions)
                {
                    options.Add(new()
                    {
                        index = (int)visibility,
                        label = visibility.GetName()
                    });
                }

                return Dropdown.Create(
                    name: Props.attributes.name,
                    className: Props.attributes.className,
                    style: Props.attributes.style,
                    options: options,
                    index: (int)Props.value,
                    action: Sappy.OnChange);
            }

            [SapTarget]
            private void OnChange(int index) => OnChange((ChatChannelVisibility)index);
        }

        [RishValueType]
        public struct VisibilityDropdownProps
        {
            [Expand]
            public VisualAttributes attributes;

            public ChatChannelVisibility value;

            public Action<ChatChannelVisibility> onChange;
        }
    }
}