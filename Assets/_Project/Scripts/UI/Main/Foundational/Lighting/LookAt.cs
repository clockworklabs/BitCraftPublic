using System;
using Motion;
using RishUI;
using RishUI.Events;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class LookAt : RishElement<AbstractLookAtProps, AbstractLookAtState>, IMountingListener, IPropsListener
    {
        private SapStem<LookAtData> OnLookAtStem { get; } = new();
        public SapTargets<LookAtData> OnLookAt => OnLookAtStem.Targets;

        private VisualElement VisualChild { get; set; }

        private SpringAnimationId<float> SmoothIntroAnimation { get; set; }
        private SpringAnimationId<Vector2> ReturnAnimation { get; set; }

        public LookAt()
        {
            RegisterCallback<VisualChangeEvent>(OnVisualChange, EventPhase.AtTargetOnly);
            RegisterCallback(Sappy.OnMouseEnter.Callback);
            RegisterCallback(Sappy.OnMouseLeave.Callback);
            RegisterCallback(Sappy.OnMouseMove.Callback);
        }

        void IMountingListener.ElementDidMount() { }
        void IMountingListener.ElementWillUnmount()
        {
            VisualChild = null;
            SmoothIntroAnimation.Stop();
            ReturnAnimation.Stop();
        }

        void IPropsListener.PropsDidChange()
        {
            UpdateOffsets();
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render() => Props.content;

        private void OnVisualChange(VisualChangeEvent evt)
        {
            VisualChild = evt.target as VisualElement;
            UpdatePivot();
        }

        [SapTarget]
        private void UpdatePivot()
        {
            if (!IsMounted || VisualChild == null) return;
            var pivot = VisualChild.LocalToWorld(VisualChild.contentRect.center);
            var delta = pivot - State.pivot;
            if (Mathf.Approximately(delta.x, 0f) && Mathf.Approximately(delta.y, 0f)) return;
            SetPivot(pivot);
            if (State.pointerPosition.HasValue)
            {
                OnMouseMoved(VisualChild.LocalToWorld(State.pointerPosition.Value) - delta);
            }
        }

        [SapTarget(typeof(EventCallback<MouseEnterEvent>))]
        private void OnMouseEnter(MouseEnterEvent evt)
        {
            SetT(0);
            SmoothIntroAnimation.Stop();
            SmoothIntroAnimation = DoMotion.Spring(Sappy.GetT, Sappy.SetT, 1);

            OnMouseMoved(evt.mousePosition);

            OnHover(true);
        }
        [SapTarget(typeof(EventCallback<MouseLeaveEvent>))]
        private void OnMouseLeave(MouseLeaveEvent evt)
        {
            SetPointerPosition(null);

            ReturnAnimation.Stop();
            ReturnAnimation = DoMotion.Spring(Sappy.GetOffsets, Sappy.SetOffsets, Vector2.zero);

            OnHover(false);
        }
        [SapTarget(typeof(EventCallback<MouseMoveEvent>))]
        private void OnMouseMove(MouseMoveEvent evt) => OnMouseMoved(evt.mousePosition);

        private void OnMouseMoved(Vector3 position)
        {
            if (VisualChild == null) return;
            var localPosition = VisualChild.WorldToLocal(position);
            SetPointerPosition(localPosition);
            UpdateOffsets();
        }

        private void UpdateOffsets()
        {
            if (!State.pointerPosition.HasValue) return;

            var pointerPosition = State.pointerPosition.Value;

            var r = ContentRect;
            var halfWidth = r.width * 0.5f;
            var halfHeight = r.height * 0.5f;
            var xOffset = Mathf.Clamp((pointerPosition.x - halfWidth) / halfWidth, -1, 1);
            var yOffset = Mathf.Clamp((pointerPosition.y - halfHeight) / halfHeight, -1, 1);

            ReturnAnimation.Stop();
            SetOffsets(xOffset, yOffset);
        }

        [SapTarget]
        private Vector2 GetOffsets() => State.offsets;
        private void SetOffsets(float xValue, float yValue) => SetOffsets(new Vector2(xValue, yValue));
        [SapTarget]
        private void SetOffsets(Vector2 value)
        {
            value.x = Mathf.Clamp(value.x, -1f, 1f);
            value.y = Mathf.Clamp(value.y, -1f, 1f);
            if (Mathf.Approximately(value.x, State.offsets.x) && Mathf.Approximately(value.y, State.offsets.y)) return;
            RishSetOffsets(value);
            SetAngles(value.y * Props.maxTiltAngle, -value.x * Props.maxTiltAngle);
        }

        private void SetAngles(float xValue, float yValue) => SetAngles(new Vector2(xValue, yValue));
        private void SetAngles(Vector2 value)
        {
            if (Mathf.Approximately(value.x, State.angles.x) && Mathf.Approximately(value.y, State.angles.y)) return;
            RishSetAngles(value);
            OnAngles(value * State.t);
        }

        [SapTarget]
        private float GetT() => State.t;
        [SapTarget]
        private void SetT(float value)
        {
            value = Mathf.Clamp01(value);
            RishSetT(value);
            OnAngles(State.angles * value);
        }

        private void OnAngles(Vector2 value)
        {
            RishOnAngles(value);

            OnLookAtStem?.Send(GetData());
        }

        private void SetPivot(Vector2 value)
        {
            if (Mathf.Approximately(value.x, State.pivot.x) && Mathf.Approximately(value.y, State.pivot.y)) return;
            RishSetPivot(value);
            OnPivot(value);

            OnLookAtStem?.Send(GetData());
        }

        public LookAtData GetData() => new LookAtData
        {
            eulerAngles = State.angles * State.t,
            pivot = State.pivot,
        };
    }

    public struct LookAtData
    {
        public Vector2 eulerAngles;
        public Vector2 pivot;
    }

    [RishValueType]
    public struct AbstractLookAtProps
    {
        [DefaultValue(20)]
        public float maxTiltAngle;

        public Element content;

        public Action<Vector2> onAngles;
        public Action<Vector2> onPivot;
        public Action<bool> onHover;
    }

    [RishValueType]
    public struct AbstractLookAtState
    {
        [IgnoreComparison]
        public Vector2 offsets;
        [IgnoreComparison]
        public Vector2 angles;
        [IgnoreComparison]
        public Vector2 pivot;
        [IgnoreComparison]
        public float t;
        [IgnoreComparison]
        public Vector2? pointerPosition;
    }
}