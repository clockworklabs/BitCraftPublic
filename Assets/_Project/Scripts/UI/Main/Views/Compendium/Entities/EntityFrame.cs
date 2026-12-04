using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class EntityFrame : RishElement<EntityFrameProps>
        {
            protected override Element Render() =>
                AbstractButton.Create(
                    normal: Props.content,
                    action: OnClicked);

            private void OnClicked() => Props.clickAction?.Invoke(Props.index);
        }

        [RishValueType]
        public struct EntityFrameProps
        {
            public int index;
            public Element content;

            [IgnoreComparison]
            public Action<int> clickAction;
        }
    }
}