using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class Shadow : RishElement<ShadowProps>
    {
        public enum Type { Modal0, Modal1, Modal2, Diamond0, Diamond1, Diamond2 }

        protected override Element Render() => Props.type switch
        {
            Type.Modal0 => ModalShadow.Create(blur: 0, opacity: Props.opacity),
            Type.Modal1 => ModalShadow.Create(blur: 1, opacity: Props.opacity),
            Type.Modal2 => ModalShadow.Create(blur: 2, opacity: Props.opacity),
            Type.Diamond0 => DiamondShadow.Create(blur: 0, opacity: Props.opacity),
            Type.Diamond1 => DiamondShadow.Create(blur: 1, opacity: Props.opacity),
            Type.Diamond2 => DiamondShadow.Create(blur: 2, opacity: Props.opacity),
            _ => throw new ArgumentException("Invalid shadow type")
        };
    }

    [RishValueType]
    public struct ShadowProps
    {
        public Shadow.Type type;
        public int? opacity;
    }
}