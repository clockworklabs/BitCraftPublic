using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class WorldSpaceElement : RishElement<WorldSpaceElementProps>, IMountingListener, IPropsListener
    {
        private WorldSpaceContext Context { get; set; }

        internal ulong Id { get; private set; }
        internal uint LayerIndex { get; private set; }

        void IMountingListener.ElementDidMount()
        {
            Context = GetFirstAncestorOfType<WorldSpaceContext>();
        }
        void IMountingListener.ElementWillUnmount()
        {
            Context?.UnregisterElement(LayerIndex, Id);
            Id = 0;
            LayerIndex = 0;
        }

        void IPropsListener.PropsDidChange()
        {
            if (Id == 0)
            {
                Id = Context?.RegisterElement(this) ?? 0;
            }
            else if (Props.layer != LayerIndex)
            {
                Context?.ChangeLayer(LayerIndex, Props.layer, Id);
            }

            LayerIndex = Props.layer;

            Context?.Dirty(Id, Props);
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render() => Element.Null;
    }

    [RishValueType]
    public struct AnchoredElement
    {
        public Anchor anchor;
        public Element element;

        public bool IsValid => element.IsValid;
    }

    [RishValueType]
    public struct WorldSpaceElementProps
    {
        public ulong id;
        public bool secondary;
        public Vector3 offset;
        public SmallHexTile? hexTile;
        public uint layer;
        public AnchoredElement inScreen;
        public AnchoredElement offScreen;

        public bool noAnimation;
        public bool showInMap;
        public float? depthDistance;
        public float? depthPower;

        public bool IsValid => inScreen.IsValid || offScreen.IsValid;
    }
}