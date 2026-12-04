using RishUI;
using Roots;
using Roots.Utils;
using Sappy;
using Unity.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class VisualPerspectiveSprite : VisualElement, IVisualElement<VisualPerspectiveSpriteProps>, IFlatObject, IMountingListener
    {
#if UNITY_EDITOR
        private const bool DEBUG = false;
#endif

        private Bridge<VisualPerspectiveSpriteProps> Bridge { get; }
        Bridge<VisualPerspectiveSpriteProps> IVisualElement<VisualPerspectiveSpriteProps>.Bridge => Bridge;
        
        private PickingManager PickingManager { get; }
        PickingManager ICustomPicking.Manager => PickingManager;
        
        private AssetsLoader _loader;
        private AssetsLoader Loader
        {
            get => _loader;
            set
            {
                if(value == _loader) return;
                
                _loader = value;

                if (value != null)
                {
                    value.Load<UnityEngine.Sprite>(MainSpriteAddress, Sappy.OnSpriteLoaded);
                    value.Load<UnityEngine.Sprite>(ShineSpriteAddress, Sappy.OnSpriteLoaded);
                    value.Load<UnityEngine.Sprite>(ShadowSpriteAddress, Sappy.OnSpriteLoaded);
                }
            }
        }

        private RishString _mainSpriteAddress;
        private RishString MainSpriteAddress
        {
            get => _mainSpriteAddress;
            set
            {
                if (RishUtils.Compare(_mainSpriteAddress, value)) return;
                
                _mainSpriteAddress = value;

                MainSprite = null;

                if (value.IsEmpty) return;
            
                if(Loader != null)
                {
                    Loader.Load<UnityEngine.Sprite>(value, Sappy.OnSpriteLoaded);
                }
            }
        }
        private UnityEngine.Sprite _mainSprite;
        private UnityEngine.Sprite MainSprite
        {
            get => _mainSprite;
            set
            {
                if (value == _mainSprite) return;
                _mainSprite = value;
                MarkDirtyRepaint();
            }
        }
        
        private RishString _shineSpriteAddress;
        private RishString ShineSpriteAddress
        {
            get => _shineSpriteAddress;
            set
            {
                if (RishUtils.Compare(_shineSpriteAddress, value)) return;
                
                _shineSpriteAddress = value;

                ShineSprite = null;

                if (value.IsEmpty) return;
            
                if(Loader != null)
                {
                    Loader.Load<UnityEngine.Sprite>(value, Sappy.OnSpriteLoaded);
                }
            }
        }
        private UnityEngine.Sprite _shineSprite;
        private UnityEngine.Sprite ShineSprite
        {
            get => _shineSprite;
            set
            {
                if (value == _shineSprite) return;
                _shineSprite = value;
                MarkDirtyRepaint();
            }
        }
        
        private RishString _shadowSpriteAddress;
        private RishString ShadowSpriteAddress
        {
            get => _shadowSpriteAddress;
            set
            {
                if (RishUtils.Compare(_shadowSpriteAddress, value)) return;
                
                _shadowSpriteAddress = value;

                ShadowSprite = null;

                if (value.IsEmpty) return;
            
                if(Loader != null)
                {
                    Loader.Load<UnityEngine.Sprite>(value, Sappy.OnSpriteLoaded);
                }
            }
        }
        private UnityEngine.Sprite _shadowSprite;
        private UnityEngine.Sprite ShadowSprite
        {
            get => _shadowSprite;
            set
            {
                if (value == _shadowSprite) return;
                _shadowSprite = value;
                MarkDirtyRepaint();
            }
        }

        private int _tessellationResolution;
        private int TessellationResolution
        {
            get => _tessellationResolution;
            set
            {
                if (value == _tessellationResolution) return;
                
                _tessellationResolution = value;

                VerticesPerRow = value + 1;
                VerticesCount = VerticesPerRow * VerticesPerRow;

                IndicesCount = value * value * 6;

                if (VerticesArray.IsCreated)
                {
                    VerticesArray.Dispose();
                }
                if (IndicesArray.IsCreated)
                {
                    IndicesArray.Dispose();
                }
                
                if(value > 0)
                {
                    VerticesArray = new NativeArray<Vertex>(VerticesCount * 3, Allocator.Persistent);
                    IndicesArray = new NativeArray<ushort>(IndicesCount, Allocator.Persistent);
                }
            }
        }
        
        private int VerticesPerRow { get; set; }
        private int VerticesCount { get; set; }
        private NativeArray<Vertex> VerticesArray { get; set; }
        
        private int IndicesCount { get; set; }
        private NativeArray<ushort> IndicesArray { get; set; }
        
        private VisualPerspectiveSpriteProps _props;
        private VisualPerspectiveSpriteProps Props
        {
            get => _props;
            set
            {
                // Force minimum 3 to support a 9-slice grid (4 vertices = 3 sections)
                TessellationResolution = Mathf.Clamp(value.tessellationResolution, 3, 10);
                MainSpriteAddress = value.address;
                ShineSpriteAddress = value.shineAddress;
                ShadowSpriteAddress = value.shadowAddress;
                
                _props = value;
                
                MarkDirtyRepaint();
            }
        }
        
        private IVisualElementScheduledItem Scheduled { get; }

        private Color _resolvedTintColor;
        private Color ResolvedTintColor
        {
            get => _resolvedTintColor;
            set
            {
                if (Mathf.Approximately(value.r, _resolvedTintColor.r) &&
                    Mathf.Approximately(value.g, _resolvedTintColor.g) &&
                    Mathf.Approximately(value.b, _resolvedTintColor.b) &&
                    Mathf.Approximately(value.a, _resolvedTintColor.a)) return;
                
                _resolvedTintColor = value;
                
                MarkDirtyRepaint();
            }
        }

        private float _resolvedOpacity;
        private float ResolvedOpacity
        {
            get => _resolvedOpacity;
            set
            {
                if (Mathf.Approximately(value, _resolvedOpacity)) return;
                
                _resolvedOpacity = value;
                
                MarkDirtyRepaint();
            }
        }

        public VisualPerspectiveSprite()
        {
            Bridge = new Bridge<VisualPerspectiveSpriteProps>(this);
            PickingManager = new RectPickingManager(Bridge);

            RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            RegisterCallback<AttachToPanelEvent>(OnAttachToPanel);
            generateVisualContent += Sappy.OnGenerateVisualContent;

            Scheduled = schedule.Execute(OnSchedule).Every(16);
        }

        void IMountingListener.ElementDidMount()
        {
            LightingData = null;
            Loader = AssetsLoader.GetLoader(this);
            
            Scheduled.Resume();
        }
        void IMountingListener.ElementWillUnmount()
        {
            Props = default;
            Loader = null;
            
            Scheduled.Pause();
        }

        void IVisualElement<VisualPerspectiveSpriteProps>.Setup(VisualPerspectiveSpriteProps props)
        {
            Props = props;
        }
        
        [SapTarget(typeof(AssetLoaded<UnityEngine.Sprite>))]
        private void OnSpriteLoaded(Asset<UnityEngine.Sprite> asset)
        {
            if (asset.address == MainSpriteAddress)
            {
                MainSprite = asset.asset;
            }
            if (asset.address == ShineSpriteAddress)
            {
                ShineSprite = asset.asset;
            }
            if (asset.address == ShadowSpriteAddress)
            {
                ShadowSprite = asset.asset;
            }
        }

        [SapTarget]
        private void OnSchedule()
        {
            ResolvedTintColor = resolvedStyle.unityBackgroundImageTintColor;
            ResolvedOpacity = resolvedStyle.opacity;
        }

        private void OnGeometryChanged(GeometryChangedEvent evt) => MarkDirtyRepaint();
        private void OnAttachToPanel(AttachToPanelEvent evt) => MarkDirtyRepaint();

        // Calculates physical vertex position and UV at a specific grid index to align with 9-slice borders
        private static void GetGridPoint(int index, int resolution, float size, float borderStart, float borderEnd, float spriteSize, out float posNorm, out float uvNorm)
        {
            if (index == 0) 
            {
                posNorm = 0f;
                uvNorm = 0f;
                return;
            }
            if (index == resolution) 
            {
                posNorm = 1f;
                uvNorm = 1f;
                return;
            }
            
            if (resolution < 3 || (Mathf.Approximately(borderStart, 0) && Mathf.Approximately(borderEnd, 0)) || spriteSize <= 0.0001f)
            {
                posNorm = index / (float)resolution;
                uvNorm = posNorm;
                return;
            }

            var drawnBorderStart = borderStart;
            var drawnBorderEnd = borderEnd;
            
            // Handle edge case where element is smaller than borders
            if (drawnBorderStart + drawnBorderEnd > size)
            {
                var scale = size / (drawnBorderStart + drawnBorderEnd);
                drawnBorderStart *= scale;
                drawnBorderEnd *= scale;
            }

            float p1;
            float u1;
            if (borderStart > 0)
            {
                p1 = drawnBorderStart / size;
                u1 = borderStart / spriteSize;
            }
            else
            {
                p1 = 1 / (float)resolution;
                u1 = p1;
            }
            if (index == 1)
            {
                posNorm = p1;
                uvNorm = u1;
                return;
            }
            
            float pEnd;
            float uEnd;
            if (borderStart > 0)
            {
                pEnd = (size - drawnBorderEnd) / size;
                uEnd = (spriteSize - borderEnd) / spriteSize;
            }
            else
            {
                pEnd = (resolution - 1) / (float)resolution;
                uEnd = pEnd;
            }
            if (index == resolution - 1)
            {
                posNorm = pEnd;
                uvNorm = uEnd;
                return;
            }

            var t = (float)(index - 1) / (resolution - 2);
            posNorm = Mathf.Lerp(p1, pEnd, t);
            uvNorm = Mathf.Lerp(u1, uEnd, t);
        }

        private static void ResolveScaleModeLayout(Rect bounds, Rect spriteRect, ScaleMode scaleMode, out Rect scaledRect, out Vector4 uvRange)
        {
            scaledRect = bounds;
            uvRange = new Vector4(0f, 0f, 1f, 1f);

            var spriteWidth = spriteRect.width;
            var spriteHeight = spriteRect.height;
            if (spriteWidth <= 0f || spriteHeight <= 0f || bounds.width <= 0f || bounds.height <= 0f)
            {
                return;
            }

            var boundsAspect = bounds.width / bounds.height;
            var spriteAspect = spriteWidth / spriteHeight;

            switch (scaleMode)
            {
                case ScaleMode.ScaleToFit:
                {
                    if (spriteAspect > boundsAspect)
                    {
                        var height = bounds.width / spriteAspect;
                        scaledRect = new Rect(bounds.xMin, bounds.center.y - height * 0.5f, bounds.width, height);
                    }
                    else
                    {
                        var width = bounds.height * spriteAspect;
                        scaledRect = new Rect(bounds.center.x - width * 0.5f, bounds.yMin, width, bounds.height);
                    }
                    break;
                }
                case ScaleMode.ScaleAndCrop:
                {
                    if (spriteAspect > boundsAspect)
                    {
                        var visibleWidth = boundsAspect / spriteAspect;
                        var inset = (1f - visibleWidth) * 0.5f;
                        uvRange.x = inset;
                        uvRange.z = 1f - inset;
                    }
                    else
                    {
                        var visibleHeight = spriteAspect / boundsAspect;
                        var inset = (1f - visibleHeight) * 0.5f;
                        uvRange.y = inset;
                        uvRange.w = 1f - inset;
                    }
                    break;
                }
            }
        }

        [SapTarget]
        // TODO: If the image rotates more than 90 degrees, we need to render the back side
        private void OnGenerateVisualContent(MeshGenerationContext mgc)
        {
            if (TessellationResolution <= 0 || MainSprite == null) return;
            var r = paddingRect;
            if(r.width < 0.1f || r.height < 0.1f) return;
            var rotation = Quaternion.Euler(Props.angles.x, Props.angles.y, 0);
            var mainTint = Props.tintColor ?? ResolvedTintColor;
            if (LightingData.HasValue && !Props.unaffectedByLighting)
            {
                mainTint = LightingData.Value.GetTintColor(mainTint, rotation);
            }
            mainTint.a *= ResolvedOpacity;
            if (mainTint.a <= 0 || Mathf.Approximately(mainTint.a, 0f)) return;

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
            
            if(float.IsNaN(pivot.x) || float.IsNaN(pivot.y) || float.IsNaN(pivot.z)) return;
            
            var spriteRect = MainSprite.rect;
            var scaleMode = Props.scaleMode ?? ScaleMode.StretchToFill;
            
#if UNITY_EDITOR
            var mainMesh = mgc.Allocate(VerticesCount, IndicesCount, DEBUG ? null : MainSprite.texture);
#else
            var mainMesh = mgc.Allocate(VerticesCount, IndicesCount, MainSprite.texture);
#endif
            var mainVertices = new NativeSlice<Vertex>(VerticesArray, 0, VerticesCount);
            var mainUV = UnityEngine.Sprites.DataUtility.GetOuterUV(MainSprite);

            var shineTint = Color.clear;
            var shadowAlpha = 0f;
            if (LightingData.HasValue && !Props.unaffectedByLighting)
            {
                var lightingData = LightingData.Value;
                if(lightingData.lights.HasValue)
                {
                    var lights = lightingData.lights.Value;
                    foreach (var light in lights)
                    {
                        var extra = GetExtraData(rotation, light);
                        shineTint += extra.shineTint;
                        shadowAlpha += extra.shadowAlpha;
                    }
                    shadowAlpha /= lights.Count;
                }
                else
                {
                    var extra = GetExtraData(rotation, DirectionalLight.Default);
                    shineTint = extra.shineTint;
                    shadowAlpha = extra.shadowAlpha;
                }
            }
            var ambientColor = LightingData?.GetAmbientColor() ?? Color.white;
            var shadowTint = new Color(ambientColor.r, ambientColor.g, ambientColor.b, shadowAlpha);

            var hasShine = shineTint.a > 0 && ShineSprite != null && !Props.unaffectedByLighting;
            MeshWriteData shineMesh;
            NativeSlice<Vertex> shineVertices;
            Vector4 shineUV;
            if (hasShine)
            {
#if UNITY_EDITOR
                shineMesh = mgc.Allocate(VerticesCount, IndicesCount, DEBUG ? null : ShineSprite.texture);
#else
                shineMesh = mgc.Allocate(VerticesCount, IndicesCount, ShineSprite.texture);
#endif
                shineVertices = new NativeSlice<Vertex>(VerticesArray, VerticesCount, VerticesCount);
                shineUV = UnityEngine.Sprites.DataUtility.GetOuterUV(ShineSprite);
            }
            else
            {
                shineMesh = null;
                shineVertices = default;
                shineUV = default;
            }

            var hasShadow = shadowTint.a > 0 && ShadowSprite != null && !Props.unaffectedByLighting;
            MeshWriteData shadowMesh;
            NativeSlice<Vertex> shadowVertices;
            Vector4 shadowUV;
            if (hasShadow)
            {
#if UNITY_EDITOR
                shadowMesh = mgc.Allocate(VerticesCount, IndicesCount, DEBUG ? null : ShadowSprite.texture);
#else
                shadowMesh = mgc.Allocate(VerticesCount, IndicesCount, ShadowSprite.texture);
#endif
                shadowVertices = new NativeSlice<Vertex>(VerticesArray, VerticesCount * 2, VerticesCount);
                shadowUV = UnityEngine.Sprites.DataUtility.GetOuterUV(ShadowSprite);
            }
            else
            {
                shadowMesh = null;
                shadowVertices = default;
                shadowUV = default;
            }

            var border = MainSprite.border;
            ResolveScaleModeLayout(r, spriteRect, scaleMode, out var scaledRect, out var uvRange);

            var padding = UnityEngine.Sprites.DataUtility.GetPadding(MainSprite); // Deal with 9-slice and padding in a better way.
            var padLeft = Mathf.Approximately(border.x, 0) ? (padding.x / spriteRect.width) * scaledRect.width : 0;
            var padBottom = Mathf.Approximately(border.y, 0) ? (padding.y / spriteRect.height) * scaledRect.height : 0;
            var padRight = Mathf.Approximately(border.z, 0) ? (padding.z / spriteRect.width) * scaledRect.width : 0;
            var padTop = Mathf.Approximately(border.w, 0) ? (padding.w / spriteRect.height) * scaledRect.height : 0;
            var visualRect = new Rect(
                scaledRect.xMin + padLeft,
                scaledRect.yMin + padTop,
                scaledRect.width - padLeft - padRight,
                scaledRect.height - padTop - padBottom
            );
            
            var vIndex = 0;
            for (int y = 0, n = TessellationResolution; y <= n; y++)
            {
                // Top border is W, Bottom border is Y
                GetGridPoint(y, n, visualRect.height, border.w, border.y, spriteRect.height, out var yPosNorm, out var uvYNorm);
                var py = Mathf.Lerp(visualRect.yMin, visualRect.yMax, yPosNorm);
                var scaledUvYNorm = Mathf.Lerp(uvRange.y, uvRange.w, uvYNorm);
                var mainUVY = Mathf.Lerp(mainUV.w, mainUV.y, scaledUvYNorm);
                var shineUVY = hasShine ? Mathf.Lerp(shineUV.w, shineUV.y, scaledUvYNorm) : 0;
                var shadowUVY = hasShadow ? Mathf.Lerp(shadowUV.w, shadowUV.y, scaledUvYNorm) : 0;

                for (var x = 0; x <= n; x++)
                {
                    // Left border is X, Right border is Z
                    GetGridPoint(x, n, visualRect.width, border.x, border.z, spriteRect.width, out var xPosNorm, out var uvXNorm);
                    var px = Mathf.Lerp(visualRect.xMin, visualRect.xMax, xPosNorm);
                    var scaledUvXNorm = Mathf.Lerp(uvRange.x, uvRange.z, uvXNorm);
                    var mainUVX = Mathf.Lerp(mainUV.x, mainUV.z, scaledUvXNorm);
                    var shineUVX = hasShine ? Mathf.Lerp(shineUV.x, shineUV.z, scaledUvXNorm) : 0;
                    var shadowUVX = hasShadow ? Mathf.Lerp(shadowUV.x, shadowUV.z, scaledUvXNorm) : 0;
                    
                    // 1. Translate point so the origin is at the center of the element
                    var localPos = new Vector3(px, py, Props.zPosition) - pivot;
                    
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

                    Color vertexTint;
                    if (Props.vertexColors.Count > 0)
                    {
                        vertexTint = mainTint * Props.vertexColors[Mathf.FloorToInt(Mathf.Repeat(vIndex, Props.vertexColors.Count))];
                    }
                    else
                    {
                        vertexTint = mainTint;
                    }
#if UNITY_EDITOR
                    if (DEBUG)
                    {
                        vertexTint *= new Color(1, 1, 1, 0.3f);
                    }
#endif
                    
                    mainVertices[vIndex] = new Vertex
                    {
                        position = vertexPosition,
                        tint = vertexTint,
                        uv = new Vector2(mainUVX, mainUVY)
                    };
                    if (hasShine)
                    {
                        shineVertices[vIndex] = new Vertex
                        {
                            position = vertexPosition,
                            tint = shineTint,
                            uv = new Vector2(shineUVX, shineUVY)
                        };
                    }
                    if (hasShadow)
                    {
                        shadowVertices[vIndex] = new Vertex
                        {
                            position = vertexPosition,
                            tint = shadowTint,
                            uv = new Vector2(shadowUVX, shadowUVY)
                        };
                    }

                    vIndex++;
                }
            }
            mainMesh.SetAllVertices(mainVertices);
            shineMesh?.SetAllVertices(shineVertices);
            shadowMesh?.SetAllVertices(shadowVertices);
            
            // Generate Indices
            var indices = new NativeSlice<ushort>(IndicesArray);
            var iIndex = 0;
            for (int y = 0, n = TessellationResolution; y < n; y++)
            {
                for (var x = 0; x < n; x++)
                {
                    var tl = (ushort)(y * VerticesPerRow + x);
                    var tr = (ushort)(tl + 1);
                    var bl = (ushort)((y + 1) * VerticesPerRow + x);
                    var br = (ushort)(bl + 1);

                    indices[iIndex++] = tl;
                    indices[iIndex++] = br;
                    indices[iIndex++] = bl;
                    
                    indices[iIndex++] = tl;
                    indices[iIndex++] = tr;
                    indices[iIndex++] = br;
                }
            }
            mainMesh.SetAllIndices(indices);
            shineMesh?.SetAllIndices(indices);
            shadowMesh?.SetAllIndices(indices);
        }
        
        private (Color shineTint, float shadowAlpha) GetExtraData(Quaternion rotation, DirectionalLight light)
        {
            var dot = light.GetDot(rotation);
            var shineT = Mathf.Clamp01(Mathf.InverseLerp(0.5f, 1f, dot));
            var shineTint = shineT > 0 ? new Color(light.color.r, light.color.g, light.color.b, shineT) : Color.clear;
            var shadowAlpha = Mathf.Clamp01(Mathf.InverseLerp(0.5f, 0f, dot));

            return (shineTint, shadowAlpha);
        }
        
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
    public struct VisualPerspectiveSpriteProps
    {
        public RishString address;
        public Color? tintColor;
        public RishList<Color> vertexColors;
        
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
    }
}
