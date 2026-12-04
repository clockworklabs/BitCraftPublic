using RishUI;
using RishUI.Events;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class ForceInScreen : RishElement<ForceInScreenProps, ForceInScreenState>, IMountingListener
    {
        public enum Axis { Both, Horizontal, Vertical }

        private VisualElement AppRoot { get; set; }

        public ForceInScreen()
        {
            RegisterCallback<VisualChangeEvent>(OnVisualChange, EventPhase.AtTargetOnly);
        }

        void IMountingListener.ElementDidMount()
        {
            var appRoot = GetFirstAncestorOfType<VisualElement>();
            while (appRoot.parent != null)
            {
                appRoot = appRoot.parent;
            }
            AppRoot = appRoot;
        }
        void IMountingListener.ElementWillUnmount() { }

        protected override Element Render() => Div.Create(
            style: new Style
            {
                translate = new Translate(State.offset.x, State.offset.y)
            },
            children: Props.content);

        private void OnVisualChange(VisualChangeEvent evt)
        {
            var appSize = AppRoot.contentRect.size;
            var worldRect = AppRoot.WorldToLocal(WorldLayout);

            var offset = new Vector2();
            if (Props.axis is Axis.Both or Axis.Horizontal)
            {
                if (worldRect.xMin < 0)
                {
                    offset.x = -worldRect.xMin;
                }
                else if (worldRect.xMax > appSize.x)
                {
                    offset.x = appSize.x - worldRect.xMax;
                }
            }
            if (Props.axis is Axis.Both or Axis.Vertical)
            {
                if (worldRect.yMin < 0)
                {
                    offset.y = -worldRect.yMin;
                }
                else if (worldRect.yMax > appSize.y)
                {
                    offset.y = appSize.y - worldRect.yMax;
                }
            }

            SetOffset(offset);
        }
    }

    [RishValueType]
    public struct ForceInScreenProps
    {
        public ForceInScreen.Axis axis;
        public Element content;
    }

    [RishValueType]
    public struct ForceInScreenState
    {
        public Vector2 offset;
    }
}