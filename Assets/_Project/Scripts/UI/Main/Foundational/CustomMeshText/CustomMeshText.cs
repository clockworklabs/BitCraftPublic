using System;
using System.Collections.Generic;
using RishUI;
using RishUI.Events;
using Sappy;
using TMPro;
using Unity.Collections;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using TextElement = UnityEngine.UIElements.TextElement;

namespace BitCraft.UI.Randy
{
    [SkipI18n]
    public abstract partial class CustomMeshText : TextElement
    {
#if UNITY_EDITOR
        private const bool DEBUG = false;
#endif

        private SapStem<bool> OnElidedStem { get; } = new();
        protected SapTargets<bool> OnElided => OnElidedStem.Targets;
        
        private LengthRange? WidthRange { get; set; }
        private LengthRange? HeightRange { get; set; }
        
        private bool _dirtyMesh;
        private bool DirtyMesh
        {
            get => _dirtyMesh;
            set
            {
                if (value == _dirtyMesh) return;
                _dirtyMesh = value;
                if(value)
                {
                    MarkDirtyRepaint();
                }
            }
        }
        
        protected new bool enableRichText
        {
            get => base.enableRichText;
            set
            {
                if (value != base.enableRichText)
                {
                    DirtyMesh = true;
                }
                base.enableRichText = value;
            }
        }
        protected new bool parseEscapeSequences
        {
            get => base.parseEscapeSequences;
            set
            {
                if (value != base.parseEscapeSequences)
                {
                    DirtyMesh = true;
                }
                base.parseEscapeSequences = value;
            }
        }

        private string _text;
        protected new string text
        {
            get => _text;
            set
            {
                if (value != _text)
                {
                    DirtyMesh = true;
                }
                _text = value;
                base.text = $"<alpha=#00>{value}";
            }
        }
        
        private VisualElement _parent;
        private VisualElement Parent
        {
            set
            {
                _parent?.UnregisterCallback<VisualChangeEvent>(Sappy.OnVisualChange);
                _parent = value;
                value?.RegisterCallback<VisualChangeEvent>(Sappy.OnVisualChange);
            }
        }
        
        private IVisualElementScheduledItem Scheduled { get; }
        
        private FontStyle _fontStyle;
        private FontStyle FontStyle
        {
            set
            {
                if (_fontStyle != value)
                {
                    DirtyMesh = true;
                }
                _fontStyle = value;
            }
        }
        private TextAnchor _textAlign;
        private TextAnchor TextAlign
        {
            set
            {
                if(_textAlign != value) {
                    DirtyMesh = true;
                }
                _textAlign = value;
            }
        }
        private FontAsset _fontAsset;
        private FontAsset FontAsset
        {
            set
            {
                if (_fontAsset != value)
                {
                    DirtyMesh = true;
                }
                _fontAsset = value;
            }
        }
        private int _fontSize;
        private int FontSize
        {
            set
            {
                if (_fontSize != value)
                {
                    DirtyMesh = true;
                }
                _fontSize = value;
            }
        }
        private Color _color;
        private Color Color
        {
            set
            {
                if (!Mathf.Approximately(value.r, _color.r) || !Mathf.Approximately(value.g, _color.g) ||
                    !Mathf.Approximately(value.b, _color.b) || !Mathf.Approximately(value.a, _color.a))
                {
                    MarkDirtyRepaint();
                }
                _color = value;
            }
        }
        private float _opacity;
        private float Opacity
        {
            set
            {
                if (!Mathf.Approximately(value, _opacity))
                {
                    MarkDirtyRepaint();
                }
                _opacity = value;
            }
        }

        protected CustomMeshText()
        {
            RegisterCallback<AttachToPanelEvent>(Sappy.OnAttachToPanel);
            RegisterCallback<DetachFromPanelEvent>(Sappy.OnDetachFromPanel);
            RegisterCallback<VisualChangeEvent>(Sappy.OnVisualChange);
            generateVisualContent += Sappy.OnGenerateVisualContent;

            Scheduled = schedule.Execute(Sappy.OnSchedule).Every(16);
        }

        [SapTarget(typeof(EventCallback<AttachToPanelEvent>))]
        private void OnAttachToPanel(AttachToPanelEvent evt)
        {
            TMPro_EventManager.FONT_PROPERTY_EVENT.Add(Sappy.OnFontPropertyChanged);
            Parent = parent;
            Scheduled.Resume();
            DirtyMesh = true;
        }
        [SapTarget(typeof(EventCallback<DetachFromPanelEvent>))]
        private void OnDetachFromPanel(DetachFromPanelEvent evt)
        {
            TMPro_EventManager.FONT_PROPERTY_EVENT.Remove(Sappy.OnFontPropertyChanged);
            Parent = null;
            Scheduled.Pause();
            Textures.Clear();
            foreach (var vertices in Vertices)
            {
                if(vertices.IsCreated)
                {
                    vertices.Dispose();
                }
            }
            Vertices.Clear();
            foreach (var indices in Indices)
            {
                if(indices.IsCreated)
                {
                    indices.Dispose();
                }
            }
            Indices.Clear();
        }

        [SapTarget(typeof(EventCallback<VisualChangeEvent>))]
        private void OnVisualChange(VisualChangeEvent evt) => OnChange();

        [SapTarget]
        private void OnSchedule()
        {
            FontStyle = resolvedStyle.unityFontStyleAndWeight;
            TextAlign = resolvedStyle.unityTextAlign;
            FontAsset = resolvedStyle.unityFontDefinition.fontAsset;
            FontSize = Mathf.RoundToInt(resolvedStyle.fontSize);
            Color = resolvedStyle.color;
            Opacity = resolvedStyle.opacity;
        }
        
        [SapTarget]
        private void OnFontPropertyChanged(bool isChanged, Object obj)
        {
            DirtyMesh = true;
        }
        
        private void OnChange()
        {
            SetSize();

            OnElidedStem.Send(isElided);

            DirtyMesh = true;
        }
        
        private List<Texture> Textures { get; } = new();
        private List<NativeArray<Vertex>> Vertices { get; } = new();
        private List<NativeArray<ushort>> Indices { get; } = new();

        [SapTarget]
        // TODO: If the label rotates more than 90 degrees, we need to render the back side
        private void OnGenerateVisualContent(MeshGenerationContext mgc)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            var r = contentRect;
            if(r.width < 0.1f || r.height < 0.1f) return;
            // var rotation = Quaternion.Euler(Props.angles.x, Props.angles.y, 0);
            // var tint = LightingData?.GetTintColor(resolvedStyle.color, rotation) ?? resolvedStyle.color;
            // tint.a *= resolvedStyle.opacity;
            // if (tint.a <= 0 || Mathf.Approximately(tint.a, 0f)) return;

            // Vector3 pivot;
            // if (Props.pivot.HasValue)
            // {
            //     var worldPivot = Props.pivot.Value;
            //     var pivot2d = this.WorldToLocal(worldPivot.sXY());
            //     pivot = new Vector3(pivot2d.x, pivot2d.y, worldPivot.z);
            // }
            // else
            // {
            //     pivot = paddingRect.center;
            // }
            //
            // if(float.IsNaN(pivot.x) || float.IsNaN(pivot.y) || float.IsNaN(pivot.z)) return;
            
            if (DirtyMesh)
            {
                Textures.Clear();
                foreach (var vertices in Vertices)
                {
                    vertices.Dispose(); // TODO: Probably not necessary in a lot of instances
                }
                Vertices.Clear();
                foreach (var indices in Indices)
                {
                    indices.Dispose(); // TODO: Probably not necessary in a lot of instances
                }
                Indices.Clear();
            
                if (!TextMeshGenerator.Generate(
                    text,
                    enableRichText,
                    resolvedStyle.unityFontStyleAndWeight,
                    resolvedStyle.unityTextAlign,
                    parseEscapeSequences,
                    r.width,
                    r.height,
                    resolvedStyle.unityFontDefinition.fontAsset,
                    resolvedStyle.fontSize,
                    out var textData)) return;
            
                var minX = textData.Rect.xMin;
                var minY = textData.Rect.yMin;
                var maxX = textData.Rect.xMax;
                var maxY = textData.Rect.yMax;
            
                for(int i = 0, n = textData.Meshes.Count; i < n; i++)
                {
                    var mesh = textData.Meshes[i];
                    var vertexCount = mesh.VertexCount;
            
                    if(vertexCount <= 0) continue;
            
                    var meshIndex = Textures.Count;
                    Textures.Add(mesh.Texture);
                    NativeArray<Vertex> vertices;
                    if (Vertices.Count <= meshIndex || !Vertices[meshIndex].IsCreated || Vertices[meshIndex].Length != vertexCount * 2)
                    {
                        vertices = new NativeArray<Vertex>(vertexCount * 2, Allocator.Persistent);
                        if (Vertices.Count <= meshIndex)
                        {
                            Vertices.Add(vertices);
                        }
                        else
                        {
                            var old = Vertices[meshIndex];
                            if (old.IsCreated)
                            {
                                old.Dispose();
                            }
                            Vertices[meshIndex] = vertices;
                        }
                    }
                    else
                    {
                        vertices = Vertices[meshIndex];
                    }
                    var indicesCount = mesh.IndexCount;
                    NativeArray<ushort> indices;
                    if (Indices.Count <= meshIndex || !Indices[meshIndex].IsCreated || Indices[meshIndex].Length != indicesCount)
                    {
                        indices = new NativeArray<ushort>(indicesCount, Allocator.Persistent);
                        if (Indices.Count <= meshIndex)
                        {
                            Indices.Add(indices);
                        }
                        else
                        {
                            var old = Indices[meshIndex];
                            if (old.IsCreated)
                            {
                                old.Dispose();
                            }
                            Indices[meshIndex] = indices;
                        }
                    }
                    else
                    {
                        indices = Indices[meshIndex];
                    }
                    
                    for (var j = 0; j < vertexCount; j++)
                    {
                        var origPos = mesh.Vertices[j];
                        var xNorm = Mathf.InverseLerp(minX, maxX, origPos.x);
                        var yNorm = 1 - Mathf.InverseLerp(minY, maxY, origPos.y);
            
                        var vertexPosition = new Vector2(Mathf.Lerp(r.xMin, r.xMax, xNorm), Mathf.Lerp(r.yMin, r.yMax, yNorm));
                
                        vertices[j] = new Vertex
                        {
                            position = vertexPosition,
                            uv = mesh.UVs[j]
                        };
                    }
                    
                    for (var j = 0; j < indicesCount; j++)
                    {
                        indices[j] = (ushort)mesh.Triangles[j];
                    }
                }
            
                for (int i = Textures.Count, n = Vertices.Count; i < n; i++)
                {
                    var extraVertices = Vertices[i];
                    if (extraVertices.IsCreated)
                    {
                        extraVertices.Dispose();
                    }
                    var extraIndices = Indices[i];
                    if (extraIndices.IsCreated)
                    {
                        extraIndices.Dispose();
                    }
                }
                Vertices.RemoveRange(Textures.Count, Vertices.Count - Textures.Count);
                Indices.RemoveRange(Textures.Count, Vertices.Count - Textures.Count);
            
                DirtyMesh = false;
            }
            
            for (int i = 0, n = Vertices.Count; i < n; i++)
            {
                var verticesArray = Vertices[i];
                var vertexCount = verticesArray.Length / 2;
                if(vertexCount <= 0) continue;
                var originalVertices = new NativeSlice<Vertex>(verticesArray, 0, vertexCount);
                var vertices = new NativeSlice<Vertex>(Vertices[i], vertexCount);
                var indices = new NativeSlice<ushort>(Indices[i]);
                
                if(GenerateMesh(originalVertices, ref vertices))
                {
#if UNITY_EDITOR
                    MeshWriteData mwd;
                    if (DEBUG)
                    {
                        mwd = mgc.Allocate(vertexCount, indices.Length); // How do I work with multiple textures?
                        for (var j = 0; j < vertexCount; j++)
                        {
                            var vertex = vertices[j];
                            vertex.tint *= new Color(1, 1, 1, 0.3f);
                            vertices[j] = vertex;
                        }
                    }
                    else
                    {
                        mwd = mgc.Allocate(vertexCount, indices.Length, Textures[i]); // How do I work with multiple textures?
                    }
#else
                    var mwd = mgc.Allocate(vertexCount, indices.Length, Textures[i]); // How do I work with multiple textures?
#endif
                    mwd.SetAllVertices(vertices);
                    mwd.SetAllIndices(indices);
                }
            }
        }

        protected abstract bool GenerateMesh(NativeSlice<Vertex> originalVertices, ref NativeSlice<Vertex> vertices);

        private void SetSize()
        {
            if (!WidthRange.HasValue && !HeightRange.HasValue)
            {
                return;
            }
            var current = layout.size;

            var parentSize = parent.layout.size;

            var (minWidth, maxWidth) = WidthRange?.ToSize(parentSize.x) ?? (0, parentSize.x);
            var (minHeight, maxHeight) = HeightRange?.ToSize(parentSize.y) ?? (0, parentSize.y);
            
            var preferredSize = DoMeasure(maxWidth, !WidthRange.HasValue ? MeasureMode.Undefined : Mathf.Approximately(minWidth, maxWidth) ? MeasureMode.Exactly : MeasureMode.AtMost, maxHeight, !HeightRange.HasValue ? MeasureMode.Undefined : Mathf.Approximately(minHeight, maxHeight) ? MeasureMode.Exactly : MeasureMode.AtMost);
            if (preferredSize.x < minWidth)
            {
                preferredSize.x = minWidth;
            }
            if (preferredSize.y < minHeight)
            {
                preferredSize.y = minHeight;
            }

            if (!Mathf.Approximately(current.x, preferredSize.x))
            {
                style.width = preferredSize.x;
                // style.maxWidth = preferredSize.x;
            }
            if (!Mathf.Approximately(current.y, preferredSize.y))
            {
                style.height = preferredSize.y;
                // style.maxHeight = preferredSize.y;
            }
        }
    }

    [RishValueType]
    public struct CustomMeshTextProps
    {
        public RishString text;
        public bool enableRichText;
        public bool parseEscapeSequences;
        public Action<bool> onElided;
    }
}
