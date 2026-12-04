using Motion;
using RishUI;
using Roots;
using UnityEngine;
using Repeat = Roots.Repeat;

namespace BitCraft.UI.Randy
{
    public partial class ReconnectWarning : RishElement<NoProps, ReconnectWarningState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            GameInitializer.OnReconnectPresentationChanged += UpdateVisibility;
            UpdateVisibility();
        }

        void IMountingListener.ElementWillUnmount()
        {
            GameInitializer.OnReconnectPresentationChanged -= UpdateVisibility;
        }

        private void UpdateVisibility() => SetVisible(GameInitializer.Shared?.ShowReconnectWarning ?? false);

        protected override Element Render() => !State.visible ? Element.Null : Div.Create(
            className: new ClassName { "absolute-fill", "align-items-center", "justify-content-center", "pointer-none" },
            children: MotionDiv.Create(
                name: "reconnect-warning",
                style: new Style
                {
                    width = 160,
                    height = 160
                },
                initial: new Initial { opacity = 1 },
                animate: new Target
                {
                    opacity = 0.2f,
                    transition = new Transition
                    {
                        opacity = new TransitionDetails(new Tween { duration = 1f, ease = Ease.Sine })
                        {
                            repeat = new Repeat { count = -1, loopType = LoopType.PingPong }
                        }
                    }
                },
                children: Image.Create(
                    spriteAddress: "UI/Loading/reconnect-warning",
                    scaleMode: ScaleMode.ScaleToFit,
                    style: new Style { width = 160, height = 160 })));
    }

    [RishValueType]
    public struct ReconnectWarningState
    {
        public bool visible;
    }
}
