using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class Square : RishElement<SquareProps>
    {
        protected override Element Render() => Sprite.Create(
            attributes: Props.attributes,
            address: Props.radius.v switch
            {
                1 => Props.outline ? "UI/shape-square-outline-5radius" : "UI/shape-square-5radius",
                2 => Props.outline ? "UI/shape-square-outline-10radius" : "UI/shape-square-10radius",
                3 => Props.outline ? "UI/shape-square-outline-20radius" : "UI/shape-square-20radius",
                4 => Props.outline ? "UI/shape-square-outline-30radius" : "UI/shape-square-30radius",
            },
            tintColor: Props.color,
            children: Props.children,
            unaffectedByLighting: Props.unaffectedByLighting);

        public struct Radius
        {
            private int _value;

            public int v => this;

            private Radius(int value)
            {
                _value = Mathf.Clamp(value, 0, 3);
            }

            public static Radius V1() => 1;
            public static Radius V2() => 2;
            public static Radius V3() => 3;
            public static Radius V4() => 4;

            public static implicit operator Radius(int value) => new Radius(value - 1);
            public static implicit operator int(Radius radius) => radius._value + 1;

            public override string ToString() => _value.ToString();
        }
    }

    [RishValueType]
    public struct SquareProps
    {
        public Square.Radius radius;
        public bool outline;
        public Color? color;
        [Expand]
        public VisualAttributes attributes;
        public Children children;
        
        public bool unaffectedByLighting;
    }
}