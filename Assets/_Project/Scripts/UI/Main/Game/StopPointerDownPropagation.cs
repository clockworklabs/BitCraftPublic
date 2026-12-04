using System.Linq;
using RishUI;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class StopPointerDownPropagation : RishElement<StopPointerDownPropagationProps>
    {
        public StopPointerDownPropagation()
        {
            RegisterCallback<PointerDownEvent>(OnPointerDown);
        }

        protected override Element Render() => Props.content;

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (Props.buttons.Count > 0 && !Props.buttons.Contains(evt.button)) return;

            evt.StopPropagation();
        }
    }

    [RishValueType]
    public struct StopPointerDownPropagationProps
    {
        public RishList<int> buttons;
        public Element content;
    }
}