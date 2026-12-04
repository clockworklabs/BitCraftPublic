using RishUI;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class Lighting : RishElement<LightingProps>, IVisualManipulator
    {
        bool IVisualManipulator.Evaluate(VisualElement descendant) => descendant is IFlatObject;
        void IVisualManipulator.Manipulate(VisualManipulationPhase phase, IManipulable manipulable)
        {
            if (manipulable.element is not IFlatObject flatObject) return;
            
            flatObject.SetLightingData(Props.lightingData);
        }

        protected override Element Render() => Props.content;

        private Color GetDirectLightColor(Vector2 eulerAngles)
        {
            var result = Color.black;
            
            var rotation = Quaternion.Euler(eulerAngles.x, eulerAngles.y, 0);
            var cardNormal = rotation * Vector3.forward;

            if (Props.lights.HasValue)
            {
                foreach (var light in Props.lights.Value)
                {
                    result += light.GetDirectColor(cardNormal);
                }
            }
            else
            {
                var defaultLight = new DirectionalLight
                {
                    direction = new Vector3(1f, -1f, 1f),
                    color = Color.white
                };
                result += defaultLight.GetDirectColor(cardNormal);
            }

            return result;
        }
    }

    [RishValueType]
    public struct LightingData
    {
        public Color ambientColor;
        public RishList<DirectionalLight>? lights;

        public Color GetTintColor(Color baseColor, Quaternion rotation) => baseColor * GetAmbientColor() + GetDirectColor(rotation);

        public Color GetAmbientColor() => new Color(ambientColor.r * ambientColor.a, ambientColor.g * ambientColor.a,  ambientColor.b * ambientColor.a, 1);
        private Color GetDirectColor(Quaternion rotation)
        {
            var result = Color.clear;
            
            var cardNormal = rotation * Vector3.forward;

            if (lights.HasValue)
            {
                foreach (var light in lights.Value)
                {
                    result += light.GetDirectColor(cardNormal);
                }
            }
            else
            {
                result += DirectionalLight.Default.GetDirectColor(cardNormal);
            }
            
            return result;
        }
    }

    public struct DirectionalLight
    {
        public Vector3 direction;
        public Color color;
        
        public static DirectionalLight Default => new()
        {
            direction = new Vector3(1f, -1f, 1f),
            color = Color.white
        };

        public float GetDot(Quaternion rotation)
        {
            var normal = rotation * Vector3.forward;
            return GetDot(normal);
        }
        public float GetDot(Vector3 normal)
        {
            var normalizedDirection = direction.normalized;
            normalizedDirection.y = -normalizedDirection.y;
            return Mathf.Clamp01(Vector3.Dot(normal, normalizedDirection));
        }
        public Color GetDirectColor(Quaternion rotation)
        {
            var normal = rotation * Vector3.forward;
            return GetDirectColor(normal);
        }
        public Color GetDirectColor(Vector3 normal)
        {
            var lightDot = GetDot(normal);
            return new Color(color.r * color.a * lightDot, color.g * color.a * lightDot, color.b * color.a * lightDot, 0);
        }
    }

    [RishValueType]
    public struct LightingProps
    {
        public Element content;

        [DefaultCode("new UnityEngine.Color(1f, 1f, 1f, 0.6f)")]
        public Color ambientColor;
        public RishList<DirectionalLight>? lights;

        public LightingData lightingData
        {
            get => new() {
                ambientColor = ambientColor,
                lights = lights
            };
            set
            {
                ambientColor = value.ambientColor;
                lights = value.lights;
            }
        }
    }
}