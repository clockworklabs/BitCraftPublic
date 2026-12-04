using System;
using RishUI;
using Roots.Utils;
using Sappy;
using Unity.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    [SkipI18n]
    public partial class VisualPerspectiveLabel : CustomMeshText, IVisualElement<VisualPerspectiveLabelProps>, IFlatObject
    {
        private Bridge<VisualPerspectiveLabelProps> Bridge { get; }
        Bridge<VisualPerspectiveLabelProps> IVisualElement<VisualPerspectiveLabelProps>.Bridge => Bridge;
        
        private PickingManager PickingManager { get; }
        PickingManager ICustomPicking.Manager => PickingManager;
        
        private VisualPerspectiveLabelProps Props { get; set; }

        public VisualPerspectiveLabel()
        {
            Bridge = new Bridge<VisualPerspectiveLabelProps>(this);
            PickingManager = new RectPickingManager(Bridge);

            OnElided.Add(Sappy.ReportElided);
        }

        void IVisualElement<VisualPerspectiveLabelProps>.Setup(VisualPerspectiveLabelProps props)
        {
            // WidthRange = props.widthRange; // TODO
            // HeightRange = props.heightRange; // TODO
            text = $"<alpha=#00>{props.text}";
            parseEscapeSequences = props.parseEscapeSequences;
            enableRichText = props.enableRichText;

            Props = props;
            MarkDirtyRepaint();
        }
        
        [SapTarget]
        private void ReportElided(bool isElided) => Props.onElided?.Invoke(isElided);

        protected override bool GenerateMesh(NativeSlice<Vertex> originalVertices, ref NativeSlice<Vertex> vertices)
        {
            var vertexCount = originalVertices.Length;
            if(vertexCount <= 0) return false;
            
            var rotation = Quaternion.Euler(Props.angles.x, Props.angles.y, 0);
            var tint = LightingData?.GetTintColor(resolvedStyle.color, rotation) ?? resolvedStyle.color;
            tint.a *= resolvedStyle.opacity;
            if (tint.a <= 0 || Mathf.Approximately(tint.a, 0f)) return false;
            
            Vector3 pivot;
            if (Props.pivot.HasValue)
            {
                var worldPivot = Props.pivot.Value;
                var pivot2d = this.WorldToLocal(worldPivot.sXY());
                pivot = new Vector3(pivot2d.x, pivot2d.y, worldPivot.z);
            }
            else
            {
                pivot = paddingRect.center;
            }
            if(float.IsNaN(pivot.x) || float.IsNaN(pivot.y) || float.IsNaN(pivot.z)) return false;
            
            for (var j = 0; j < vertexCount; j++)
            {
                var originalVertex = originalVertices[j];
            
                // 1. Translate point so the origin is at the center of the element
                var localPos = new Vector3(originalVertex.position.x, originalVertex.position.y, Props.zPosition) - pivot;
            
                // 2. Apply 3D rotation
                var rotatedPos = rotation * localPos;
                    
                // 3. Apply perspective projection
                var z = rotatedPos.z + Props.perspectiveDistance;
                if(!Mathf.Approximately(z, 0))
                {
                    var perspectiveFactor = Props.perspectiveDistance / z;
                    rotatedPos.x *= perspectiveFactor;
                    rotatedPos.y *= perspectiveFactor;
                }
                    
                var vertexPosition = rotatedPos + pivot;
                vertexPosition.z = 0;
            
                vertices[j] = new Vertex
                {
                    position = vertexPosition,
                    uv = originalVertex.uv,
                    tint = tint,
                };
            }

            return true;
        }
        
        public override bool ContainsPoint(Vector2 localPoint) => PickingManager.ContainsPoint(localPoint);
        
        private LightingData? LightingData { get; set; }
        
        Vector2 IFlatObject.GetEulerAngles() => Props.angles;
        void IFlatObject.SetLightingData(LightingData value)
        {
            if (RishUtils.SmartCompare(LightingData, value)) return;
            
            LightingData = value;
            MarkDirtyRepaint();
        }
    }

    [RishValueType]
    public struct VisualPerspectiveLabelProps
    {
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
    }
}
