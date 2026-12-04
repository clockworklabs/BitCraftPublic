using System.Collections.Generic;
using Motion;
using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class ChatBubbles
    {
        public partial class TransformBubble : RishElement<TransformBubbleProps, TransformBubbleState>, IPropsListener
        {
            private CountdownId UpdateCountdown { get; set; }

            private Transform _transform;
            private Transform Transform
            {
                get => _transform;
                set
                {
                    if (_transform == value) return;

                    UpdateCountdown.Stop();
                    _transform = value;
                    if (value == null) return;
                    UpdateWorldPosition();
                    var duration = Props.endTime - Time.time;
                    if (duration <= 0) return;
                    UpdateCountdown = DoMotion.Countdown(duration, null).OnStep(Sappy.OnStep);
                }
            }

            void IPropsListener.PropsDidChange()
            {
                Transform = Transforms.GetValueOrDefault(Props.instanceId);
            }
            void IPropsListener.PropsWillChange()
            {
                Transform = null;
            }

            protected override Element Render() => State.worldPosition.HasValue
                ? Bubble.Create(worldPosition: State.worldPosition.Value, message: Props.message, skipI18N: false, noAnimation: Props.noAnimation)
                : Element.Null;

            [SapTarget]
            private void OnStep(float _) => UpdateWorldPosition();
            private void UpdateWorldPosition() => SetWorldPosition(Transform.position + Vector3.up * 9);
        }

        [RishValueType]
        public struct TransformBubbleProps
        {
            public int instanceId;
            public RishString message;
            public float endTime;
            public bool noAnimation;
        }

        [RishValueType]
        public struct TransformBubbleState
        {
            public Vector3? worldPosition;
        }
    }
}