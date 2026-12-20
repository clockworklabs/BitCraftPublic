using RishUI;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class TradeFinderModal
    {
        public partial class RarityLabel : RishElement<RarityLabelProps, RarityLabelState>, IManualState, IPropsListener
        {
            private TextElement Label { get; set; }

            public RarityLabel()
            {
                RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            }

            void IManualState.Restart()
            {
                Label = null;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => H6.Create(
                className: $"text-{Props.rarity.ToString()}",
                style: State.preferredSize.HasValue
                    ? new Style
                    {
                        minWidth = State.preferredSize.Value,
                        maxWidth = State.preferredSize.Value,
                        width = State.preferredSize.Value
                    }
                    : default,
                text: Props.rarity.GetName());

            private void OnGeometryChanged(GeometryChangedEvent evt)
            {
                if (evt.target is not TextElement label) return;

                Label = label;

                Setup();
            }

            private void Setup()
            {
                if (Label == null)
                {
                    SetPreferredSize(null);
                    return;
                }
                var preferredSize = Label.MeasureTextSize($"<style=h6><noparse>{{0}}</noparse></style>|~{Props.rarity.GetName()}", 200, VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined);
                SetPreferredSize(preferredSize.x);
            }
        }

        [RishValueType]
        public struct RarityLabelProps
        {
            public Rarity rarity;
        }

        [RishValueType]
        public struct RarityLabelState
        {
            public float? preferredSize;
        }
    }
}