using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class PerspectiveSprite : RishElement<PerspectiveSpriteProps>
    {
        private const bool ExtraPerformant = true;
        
        protected override Element Render()
        {
            if (ExtraPerformant && Mathf.Approximately(Props.angles.x, 0f) && Mathf.Approximately(Props.angles.y, 0f) && Mathf.Approximately(Props.zPosition, 0f))
            {
                return Image.Create(
                    attributes: Props.attributes,
                    spriteAddress: Props.address,
                    tintColor: Props.tintColor,
                    scaleMode: Props.scaleMode,
                    children: Props.children);
            }

            return VisualPerspectiveSprite.Create(
                attributes: Props.attributes,
                address: Props.address,
                tintColor: Props.tintColor,
                scaleMode: Props.scaleMode,
                shineAddress: Props.shineAddress,
                shadowAddress: Props.shadowAddress,
                angles: Props.angles,
                perspectiveDistance: Props.perspectiveDistance,
                pivot: Props.pivot,
                zPosition: Props.zPosition,
                tessellationResolution: Props.tessellationResolution,
                unaffectedByLighting: Props.unaffectedByLighting,
                children: Props.children);
        }
    }

    [RishValueType]
    public struct PerspectiveSpriteProps
    {
        [Expand]
        public VisualAttributes attributes;
        
        public RishString address;
        public Color? tintColor;
        
        public ScaleMode? scaleMode;

        public RishString shineAddress;
        public RishString shadowAddress;

        public Vector2 angles;
        /// <summary>
        /// Lower = more extreme perspective
        /// </summary>
        [DefaultValue(900)]
        public float perspectiveDistance;
        /// <summary>
        /// Pivot to rotate around in world coordinates.
        /// </summary>
        public Vector3? pivot;
        /// <summary>
        /// z points away from the camera.
        /// </summary>
        public float zPosition;
        
        [DefaultValue(3)] // Adjusted default to match 3x3 min requirement
        public int tessellationResolution;
        
        public bool unaffectedByLighting;

        public Children children;
    }
}
