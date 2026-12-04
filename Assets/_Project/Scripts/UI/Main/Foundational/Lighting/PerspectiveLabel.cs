using System;
using RishUI;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    [SkipI18n]
    public partial class PerspectiveLabel : RishElement<PerspectiveLabelProps>
    {
        protected override Element Render()
        {
            var text = Props.text.value.Replace(Internationalization.I18N.NO_LOCALIZATION_MARKER, "", System.StringComparison.OrdinalIgnoreCase);

            if (Mathf.Approximately(Props.angles.x, 0f) && Mathf.Approximately(Props.angles.y, 0f) && Mathf.Approximately(Props.zPosition, 0f))
            {
                return RishUI.Elements.Label.Create(
                    attributes: Props.attributes,
                    text: text,
                    enableRichText: Props.enableRichText,
                    parseEscapeSequences: Props.parseEscapeSequences,
                    onElided: SappyProps.OnElided,
                    children: Props.children);
            }

            return VisualPerspectiveLabel.Create(
                attributes: Props.attributes,
                text: text,
                enableRichText: Props.enableRichText,
                parseEscapeSequences: Props.parseEscapeSequences,
                onElided: SappyProps.OnElided,
                angles: Props.angles,
                perspectiveDistance: Props.perspectiveDistance,
                pivot: Props.pivot,
                zPosition: Props.zPosition,
                children: Props.children);
        }
    }

    [RishValueType]
    public struct PerspectiveLabelProps
    {
        [Expand]
        public VisualAttributes attributes;

        public RishString text;
        public bool enableRichText;
        public bool parseEscapeSequences;
        public Action<bool> onElided;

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

        public Children children;
    }
}