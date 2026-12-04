using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class Sprite : RishElement<SpriteProps, SpriteState>, IMountingListener
    {
        private LookAt _lookAt;
        private LookAt LookAt
        {
            get => _lookAt;
            set
            {
                _lookAt?.OnLookAt.Remove(SappyState.SetLookAtData);
                _lookAt = value;
                if (value != null)
                {
                    value.OnLookAt.Add(SappyState.SetLookAtData);
                    SetLookAtData(value.GetData());
                }
            }
        }

        void IMountingListener.ElementDidMount()
        {
            LookAt = GetFirstAncestorOfType<LookAt>();
        }
        void IMountingListener.ElementWillUnmount()
        {
            LookAt = null;
        }
        
        protected override Element Render() => LookAt == null
            ? Image.Create(
                attributes: Props.attributes,
                spriteAddress: Props.address,
                scaleMode: Props.scaleMode,
                tintColor: Props.tintColor,
                children: Props.children)
            : PerspectiveSprite.Create(
                attributes: Props.attributes,
                address: Props.address,
                scaleMode: Props.scaleMode,
                tintColor: Props.tintColor,
                children: Props.children,
                angles: State.lookAtData.eulerAngles,
                pivot: State.lookAtData.pivot,
                unaffectedByLighting: Props.unaffectedByLighting);
    }

    [RishValueType]
    public struct SpriteProps
    {
        [Expand]
        public VisualAttributes attributes;
        
        public RishString address;
        public ScaleMode? scaleMode;
        public Color? tintColor;

        public Children children;
        
        public bool unaffectedByLighting;
    }
    [RishValueType]
    public struct SpriteState
    {
        public LookAtData lookAtData;
    }
}