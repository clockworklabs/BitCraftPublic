using System.Collections.Generic;
using System.Text.RegularExpressions;
using Sappy;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using FontStyles = TMPro.FontStyles;

namespace BitCraft.UI.Randy
{
    [SkipI18n]
    public static partial class TextMeshGenerator
    {
        public readonly struct MeshData
        {
            public MeshData(Texture texture, Vector3[] vertices, Vector2[] uvs, int[] triangles, int vertexCount, int indexCount)
            {
                Texture = texture;
                Vertices = vertices;
                UVs = uvs;
                Triangles = triangles;
                VertexCount = vertexCount;
                IndexCount = indexCount;
            }

            public Texture Texture { get; }
            public Vector3[] Vertices { get; }
            public Vector2[] UVs { get; }
            public int[] Triangles { get; }
            public int VertexCount { get; }
            public int IndexCount { get; }
        }

        public readonly struct TextData
        {
            public TextData(List<MeshData> meshes, Rect rect)
            {
                Meshes = meshes;
                Rect = rect;
            }

            public List<MeshData> Meshes { get; }
            public Rect Rect { get; }
        }

        private struct GlyphQuad
        {
            public int AtlasIndex;
            public int LineIndex;
            public float XMin;
            public float YMin;
            public float XMax;
            public float YMax;
            public GlyphRect GlyphRect;
        }

        private struct LineMetrics
        {
            public float MinX;
            public float MaxX;
        }

        private static TMP_Text _generator;
        private static TMP_Text Generator
        {
            get
            {
                if (_generator == null)
                {
                    _generator = Object.Instantiate(Resources.Load<TMP_Text>("TextGenerator"));
                    var gameObject = _generator.gameObject;
                    gameObject.SetActive(false);
                    Object.DontDestroyOnLoad(gameObject);
                }

                return _generator;
            }
        }

        private static ComputeShader _computeShader;
        private static ComputeShader ComputeShader
        {
            get
            {
                if (_computeShader == null)
                {
                    _computeShader = Resources.Load<ComputeShader>("FontAlphaShader");
                }

                return _computeShader;
            }
        }

        private static Dictionary<FontAsset, Dictionary<int, TMP_FontAsset>> Fonts { get; } = new();
        private static Dictionary<Texture2D, RenderTexture> RenderTextures { get; } = new();

        public static bool Generate(string text, bool enableRichText, FontStyle fontStyle, TextAnchor textAlign, bool parseEscapeSequences, float width, float height, FontAsset fontAsset, float fontSize, out TextData textData) => Generate(text, enableRichText, fontStyle, textAlign, parseEscapeSequences, new Vector2(width, height), fontAsset, Mathf.RoundToInt(fontSize), out textData);
        public static bool Generate(string text, bool enableRichText, FontStyle fontStyle, TextAnchor textAlign, bool parseEscapeSequences, float width, float height, FontAsset fontAsset, int fontSize, out TextData textData) => Generate(text, enableRichText, fontStyle, textAlign, parseEscapeSequences, new Vector2(width, height), fontAsset, fontSize, out textData);
        public static bool Generate(string text, bool enableRichText, FontStyle fontStyle, TextAnchor textAlign, bool parseEscapeSequences, Vector2 extents, FontAsset fontAsset, float fontSize, out TextData textData) => Generate(text, enableRichText, fontStyle, textAlign, parseEscapeSequences, extents, fontAsset, Mathf.RoundToInt(fontSize), out textData);
        public static bool Generate(string text, bool enableRichText, FontStyle fontStyle, TextAnchor textAlign, bool parseEscapeSequences, Vector2 extents, FontAsset fontAsset, int fontSize, out TextData textData)
        {
            if (fontAsset == null)
            {
                textData = default;
                return false;
            }

            return fontAsset.sourceFontFile == null
                ? GenerateStatic(text, enableRichText, textAlign, extents, fontAsset, fontSize, out textData)
                : GenerateDynamic(text, enableRichText, fontStyle, textAlign, parseEscapeSequences, extents, fontAsset, fontSize, out textData);
        }

        private static bool GenerateDynamic(string text, bool enableRichText, FontStyle fontStyle, TextAnchor textAlign, bool parseEscapeSequences, Vector2 extents, FontAsset fontAsset, int fontSize, out TextData textData)
        {
            fontSize *= 10;
            var tmpFontAsset = Get(fontAsset, fontSize);

            if (tmpFontAsset == null)
            {
                textData = default;
                return false;
            }

            Generator.rectTransform.sizeDelta = extents;

            var cleanedUpText = TransformUnits(text, out var cspace);
            Generator.text = cleanedUpText;

            Generator.font = tmpFontAsset;
            Generator.color = Color.white;
            Generator.fontSize = fontSize;
            Generator.richText = enableRichText;
            Generator.fontStyle = fontStyle switch
            {
                FontStyle.Normal => FontStyles.Normal,
                FontStyle.Bold => FontStyles.Bold,
                FontStyle.Italic => FontStyles.Italic,
                FontStyle.BoldAndItalic => FontStyles.Bold | FontStyles.Italic,
            };
            Generator.alignment = textAlign switch
            {
                TextAnchor.UpperLeft => TextAlignmentOptions.TopLeft,
                TextAnchor.UpperCenter => TextAlignmentOptions.Top,
                TextAnchor.UpperRight => TextAlignmentOptions.TopRight,
                TextAnchor.MiddleLeft => TextAlignmentOptions.Left,
                TextAnchor.MiddleCenter => TextAlignmentOptions.Center,
                TextAnchor.MiddleRight => TextAlignmentOptions.Right,
                TextAnchor.LowerLeft => TextAlignmentOptions.BottomLeft,
                TextAnchor.LowerCenter => TextAlignmentOptions.Bottom,
                TextAnchor.LowerRight => TextAlignmentOptions.BottomRight,
            };
            Generator.enableAutoSizing = false;
            Generator.enableWordWrapping = true; // TODO: From props or resolvedStyle
            Generator.overflowMode = TextOverflowModes.Overflow; // TODO: From props or resolvedStyle
            Generator.parseCtrlCharacters = parseEscapeSequences; // TODO: Is this correct?
            Generator.characterSpacing = cspace / fontSize;

            Generator.ClearMesh();
            Generator.ForceMeshUpdate(true);

            var textInfo = Generator.textInfo;
            if (textInfo == null || textInfo.characterCount <= 0 || textInfo.meshInfo.Length <= 0)
            {
                textData = default;
                return false;
            }

            var meshes = new List<MeshData>(textInfo.meshInfo.Length);
            for (int i = 0, n = textInfo.meshInfo.Length; i < n; i++)
            {
                var meshInfo = textInfo.meshInfo[i];
                if (meshInfo.vertexCount <= 0) continue;
                var indexCount = meshInfo.vertexCount / 4 * 6;

                meshes.Add(new MeshData(
                    GetTexture(meshInfo.material.mainTexture as Texture2D),
                    meshInfo.vertices,
                    meshInfo.uvs0,
                    meshInfo.triangles,
                    meshInfo.vertexCount,
                    indexCount));
            }

            if (meshes.Count <= 0)
            {
                textData = default;
                return false;
            }

            textData = new TextData(meshes, Generator.rectTransform.rect);
            return true;
        }

        private static bool GenerateStatic(string text, bool enableRichText, TextAnchor textAlign, Vector2 extents, FontAsset fontAsset, int fontSize, out TextData textData)
        {
            var cleanedUpText = TransformUnitsStatic(text, out var cspace, out var customLineHeight);
            cleanedUpText = AlphaTagRegex.Replace(cleanedUpText, string.Empty);
            if (enableRichText)
            {
                cleanedUpText = RichTextRegex.Replace(cleanedUpText, string.Empty);
            }

            if (string.IsNullOrEmpty(cleanedUpText))
            {
                textData = default;
                return false;
            }

            var faceLineHeight = fontAsset.faceInfo.lineHeight > 0.0001f ? fontAsset.faceInfo.lineHeight : fontAsset.faceInfo.pointSize;
            if (faceLineHeight <= 0.0001f) faceLineHeight = fontSize;

            var lineHeight = customLineHeight ?? fontSize;
            var scale = lineHeight / faceLineHeight;

            var quads = new List<GlyphQuad>(cleanedUpText.Length);
            var lines = new List<LineMetrics>();
            var currentLine = new LineMetrics
            {
                MinX = float.PositiveInfinity,
                MaxX = float.NegativeInfinity
            };

            float penX = 0;
            float baselineY = 0;
            int lineIndex = 0;

            for (int i = 0, n = cleanedUpText.Length; i < n; i++)
            {
                var c = cleanedUpText[i];
                if (c == '\r') continue;

                if (c == '\n')
                {
                    FinalizeLine(lines, ref currentLine, penX);
                    lineIndex++;
                    penX = 0;
                    baselineY -= lineHeight;
                    currentLine = new LineMetrics
                    {
                        MinX = float.PositiveInfinity,
                        MaxX = float.NegativeInfinity
                    };
                    continue;
                }

                if (!fontAsset.characterLookupTable.TryGetValue(c, out var character) || character?.glyph == null)
                {
                    penX += GetMissingAdvance(c, fontAsset, scale);
                    continue;
                }

                var glyph = character.glyph;
                var metrics = glyph.metrics;

                var xMin = penX + metrics.horizontalBearingX * scale;
                var yMax = baselineY + metrics.horizontalBearingY * scale;
                var xMax = xMin + metrics.width * scale;
                var yMin = yMax - metrics.height * scale;

                quads.Add(new GlyphQuad
                {
                    AtlasIndex = (int)glyph.atlasIndex,
                    LineIndex = lineIndex,
                    XMin = xMin,
                    YMin = yMin,
                    XMax = xMax,
                    YMax = yMax,
                    GlyphRect = glyph.glyphRect
                });

                currentLine.MinX = Mathf.Min(currentLine.MinX, xMin);
                currentLine.MaxX = Mathf.Max(currentLine.MaxX, xMax);

                penX += metrics.horizontalAdvance * scale + cspace;
            }

            FinalizeLine(lines, ref currentLine, penX);

            if (quads.Count <= 0)
            {
                textData = default;
                return false;
            }

            var bounds = GetBounds(quads);
            var verticalOffset = GetVerticalOffset(textAlign, extents.y, bounds.yMin, bounds.yMax);

            var groupedQuads = new Dictionary<int, List<GlyphQuad>>();
            for (int i = 0, n = quads.Count; i < n; i++)
            {
                var quad = quads[i];
                if (!groupedQuads.TryGetValue(quad.AtlasIndex, out var atlasQuads))
                {
                    atlasQuads = new List<GlyphQuad>();
                    groupedQuads.Add(quad.AtlasIndex, atlasQuads);
                }
                atlasQuads.Add(quad);
            }

            var meshes = new List<MeshData>(groupedQuads.Count);
            foreach (var pair in groupedQuads)
            {
                var atlasTexture = fontAsset.atlasTextures[pair.Key];
                if (atlasTexture == null) continue;

                var atlasQuads = pair.Value;
                var vertices = new Vector3[atlasQuads.Count * 4];
                var uvs = new Vector2[atlasQuads.Count * 4];
                var triangles = new int[atlasQuads.Count * 6];

                for (int i = 0, n = atlasQuads.Count; i < n; i++)
                {
                    var quad = atlasQuads[i];
                    var line = lines[quad.LineIndex];
                    var horizontalOffset = GetHorizontalOffset(textAlign, extents.x, line.MinX, line.MaxX);

                    var xMin = quad.XMin + horizontalOffset;
                    var xMax = quad.XMax + horizontalOffset;
                    var yMin = quad.YMin + verticalOffset;
                    var yMax = quad.YMax + verticalOffset;

                    var uvMinX = quad.GlyphRect.x / (float)atlasTexture.width;
                    var uvMaxX = (quad.GlyphRect.x + quad.GlyphRect.width) / (float)atlasTexture.width;
                    var uvMinY = quad.GlyphRect.y / (float)atlasTexture.height;
                    var uvMaxY = (quad.GlyphRect.y + quad.GlyphRect.height) / (float)atlasTexture.height;

                    var vertexIndex = i * 4;
                    vertices[vertexIndex + 0] = new Vector3(xMin, yMin, 0);
                    vertices[vertexIndex + 1] = new Vector3(xMin, yMax, 0);
                    vertices[vertexIndex + 2] = new Vector3(xMax, yMax, 0);
                    vertices[vertexIndex + 3] = new Vector3(xMax, yMin, 0);

                    uvs[vertexIndex + 0] = new Vector2(uvMinX, uvMinY);
                    uvs[vertexIndex + 1] = new Vector2(uvMinX, uvMaxY);
                    uvs[vertexIndex + 2] = new Vector2(uvMaxX, uvMaxY);
                    uvs[vertexIndex + 3] = new Vector2(uvMaxX, uvMinY);

                    var triangleIndex = i * 6;
                    triangles[triangleIndex + 0] = vertexIndex + 0;
                    triangles[triangleIndex + 1] = vertexIndex + 1;
                    triangles[triangleIndex + 2] = vertexIndex + 2;
                    triangles[triangleIndex + 3] = vertexIndex + 2;
                    triangles[triangleIndex + 4] = vertexIndex + 3;
                    triangles[triangleIndex + 5] = vertexIndex + 0;
                }

                meshes.Add(new MeshData(GetTexture(atlasTexture), vertices, uvs, triangles, vertices.Length, triangles.Length));
            }

            if (meshes.Count <= 0)
            {
                textData = default;
                return false;
            }

            textData = new TextData(meshes, new Rect(0, 0, extents.x, extents.y));
            return true;
        }

        private static TMP_FontAsset Get(FontAsset fontAsset, int fontSize)
        {
            if (fontAsset == null) return null;

            var sourceFont = fontAsset.sourceFontFile;
            if (sourceFont == null) return null;

            if (!Fonts.TryGetValue(fontAsset, out var sizes))
            {
                sizes = new Dictionary<int, TMP_FontAsset>();
                Fonts.Add(fontAsset, sizes);
            }
            if (!sizes.TryGetValue(fontSize, out var tmpFontAsset))
            {
                tmpFontAsset = TMP_FontAsset.CreateFontAsset(
                    font: sourceFont,
                    samplingPointSize: fontSize,
                    atlasPadding: 4,
                    renderMode: GlyphRenderMode.RASTER,
                    atlasWidth: 4096,
                    atlasHeight: 4096,
                    atlasPopulationMode: TMPro.AtlasPopulationMode.Dynamic,
                    enableMultiAtlasSupport: true);

                tmpFontAsset.faceInfo = fontAsset.faceInfo;

                for (int i = 0, n = fontAsset.fontWeightTable.Length; i < n; i++)
                {
                    var originalFontWeight = fontAsset.fontWeightTable[i];
                    tmpFontAsset.fontWeightTable[i] = new TMP_FontWeightPair
                    {
                        regularTypeface = i == 4 || originalFontWeight.regularTypeface == fontAsset ? tmpFontAsset : Get(originalFontWeight.regularTypeface, fontSize),
                        italicTypeface = Get(originalFontWeight.italicTypeface, fontSize)
                    };
                }

                sizes.Add(fontSize, tmpFontAsset);
            }

            return tmpFontAsset;
        }

        private static void FinalizeLine(List<LineMetrics> lines, ref LineMetrics line, float penX)
        {
            if (float.IsPositiveInfinity(line.MinX))
            {
                line.MinX = 0;
                line.MaxX = penX;
            }

            lines.Add(line);
        }

        private static Rect GetBounds(List<GlyphQuad> quads)
        {
            var minX = float.PositiveInfinity;
            var minY = float.PositiveInfinity;
            var maxX = float.NegativeInfinity;
            var maxY = float.NegativeInfinity;

            for (int i = 0, n = quads.Count; i < n; i++)
            {
                var quad = quads[i];
                minX = Mathf.Min(minX, quad.XMin);
                minY = Mathf.Min(minY, quad.YMin);
                maxX = Mathf.Max(maxX, quad.XMax);
                maxY = Mathf.Max(maxY, quad.YMax);
            }

            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        private static float GetHorizontalOffset(TextAnchor textAlign, float width, float minX, float maxX)
        {
            var lineWidth = maxX - minX;
            return textAlign switch
            {
                TextAnchor.UpperCenter or TextAnchor.MiddleCenter or TextAnchor.LowerCenter => (width - lineWidth) * 0.5f - minX,
                TextAnchor.UpperRight or TextAnchor.MiddleRight or TextAnchor.LowerRight => width - maxX,
                _ => -minX
            };
        }

        private static float GetVerticalOffset(TextAnchor textAlign, float height, float minY, float maxY)
        {
            var textHeight = maxY - minY;
            return textAlign switch
            {
                TextAnchor.MiddleLeft or TextAnchor.MiddleCenter or TextAnchor.MiddleRight => (height - textHeight) * 0.5f - minY,
                TextAnchor.LowerLeft or TextAnchor.LowerCenter or TextAnchor.LowerRight => -minY,
                _ => height - maxY
            };
        }

        private static float GetMissingAdvance(char c, FontAsset fontAsset, float scale)
        {
            return c switch
            {
                ' ' => Mathf.Max(fontAsset.faceInfo.tabWidth * 0.5f * scale, 1f),
                '\t' => Mathf.Max(fontAsset.faceInfo.tabWidth * scale, 1f),
                _ => 0
            };
        }

        private static readonly int Result = Shader.PropertyToID("Result");
        private static readonly int Source = Shader.PropertyToID("Source");

        public static Texture GetTexture(Texture2D input)
        {
            var width = input.width;
            var height = input.height;

            if (!RenderTextures.TryGetValue(input, out var renderTexture) || renderTexture == null || !renderTexture.IsCreated() || renderTexture.width != width || renderTexture.height != height)
            {
                renderTexture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
                {
                    enableRandomWrite = true
                };
                renderTexture.Create();

                RenderTextures[input] = renderTexture;
            }

            var kernel = ComputeShader.FindKernel("CSMain");
            ComputeShader.SetTexture(kernel, Source, input);
            ComputeShader.SetTexture(kernel, Result, renderTexture);

            var groupsX = Mathf.CeilToInt(width / 8f);
            var groupsY = Mathf.CeilToInt(height / 8f);

            ComputeShader.Dispatch(kernel, groupsX, groupsY, 1);

            return renderTexture;
        }

        private static readonly Regex UnitsTransformationRegex = new Regex(@"<(line-height|cspace)=(\d*\.?\d+)(px|pt)>", RegexOptions.Compiled);
        private static readonly Regex ClosingTagsRegex = new Regex(@"<\\(line-height|cspace)>", RegexOptions.Compiled);
        private static readonly Regex AlphaTagRegex = new Regex(@"</?alpha(?:=[^>]*)?>", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex RichTextRegex = new Regex(@"<[^>]+>", RegexOptions.Compiled);

        private static string TransformUnits(string originalText, out float cspace)
        {
            float? lineHeight = null;
            cspace = 0;

            var matches = UnitsTransformationRegex.Matches(originalText);
            if (matches.Count <= 0) return originalText;

            for (int i = 0, n = matches.Count; i < n; i++)
            {
                var match = matches[i];
                var stringValue = match.Groups[2].Value;
                float? value = int.TryParse(stringValue, out var intValue)
                    ? intValue
                    : float.TryParse(stringValue, out var floatValue)
                        ? floatValue
                        : null;

                if (value == null) continue;

                var tag = match.Groups[1].Value;
                switch (tag)
                {
                    case "line-height":
                        lineHeight = value.Value * 10;
                        break;
                    case "cspace":
                        cspace = value.Value * 1000;
                        break;
                }
            }

            var result = ClosingTagsRegex.Replace(UnitsTransformationRegex.Replace(originalText, Sappy.RemoveMatch), Sappy.RemoveMatch);
            return lineHeight.HasValue ? $"<line-height={lineHeight.Value}>{result}" : result;
        }

        private static string TransformUnitsStatic(string originalText, out float cspace, out float? lineHeight)
        {
            cspace = 0;
            lineHeight = null;

            var matches = UnitsTransformationRegex.Matches(originalText);
            if (matches.Count <= 0) return originalText;

            for (int i = 0, n = matches.Count; i < n; i++)
            {
                var match = matches[i];
                var stringValue = match.Groups[2].Value;
                float? value = int.TryParse(stringValue, out var intValue)
                    ? intValue
                    : float.TryParse(stringValue, out var floatValue)
                        ? floatValue
                        : null;

                if (value == null) continue;

                switch (match.Groups[1].Value)
                {
                    case "line-height":
                        lineHeight = value.Value;
                        break;
                    case "cspace":
                        cspace = value.Value;
                        break;
                }
            }

            return ClosingTagsRegex.Replace(UnitsTransformationRegex.Replace(originalText, Sappy.RemoveMatch), Sappy.RemoveMatch);
        }

        [SapTarget(typeof(MatchEvaluator))]
        private static string RemoveMatch(Match _) => string.Empty;
    }
}
