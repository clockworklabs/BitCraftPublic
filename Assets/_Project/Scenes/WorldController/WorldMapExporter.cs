using System;
using System.Collections.Generic;
using System.IO;
using BitCraft.Spacetime;
using UnityEngine;
using Global = BitCraft.Global;
using Object = UnityEngine.Object;
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine.TextCore.Text;
#endif

namespace BitCraft
{
    public enum WatchtowerMarkerStyle
    {
        Sprite,
        Dot
    }

    /// <summary>
    /// MonoBehaviour: settings for world map export and the capture/export implementation.
    /// RequestExport runs the full export; CapturePreview returns a texture for UI preview (Editor only).
    /// </summary>
    public class WorldMapExporter : MonoBehaviour
    {
        public string OutputDirectory = "Exports/WorldMap";
        public int Resolution = 4096;
        public bool IncludeBiomes = true;
        public bool IncludeEmpire = true;
        public bool IncludeWatchtowerOutlines = true;
        public Color WatchtowerOutlineColor = Color.white;
        public bool IncludeWatchtowers = true;
        public WatchtowerMarkerStyle WatchtowerMarkerStyle = WatchtowerMarkerStyle.Sprite;
        [Range(0.0001f, 3f)]
        public float WatchtowerMarkerSize = 1f;
        public Color WatchtowerDotColor = Color.white;
        public bool PreviewWatchtowerMarkers;
        public bool ExportLayersSeparately;
        public bool PreviewWatchtowerOutlines;

        /// <summary>
        /// Trigger export from UI. In Editor runs capture and writes PNGs; in build invokes callback with message.
        /// </summary>
        public void RequestExport(Action<string> statusCallback = null)
        {
#if UNITY_EDITOR
            PerformExportImpl(statusCallback);
#else
            statusCallback?.Invoke("Export is only available in the Editor.");
#endif
        }

        /// <summary>
        /// Capture at given resolution using current settings. For UI preview (Editor only). Caller must destroy returned texture.
        /// </summary>
        public bool CapturePreview(int resolution, out Texture2D texture, out string error)
        {
#if UNITY_EDITOR
            var renderer = GlobalWorldMapRenderer.Instance;
            var globalConn = T_WorldControllerConnection.GlobalConnection;
            return CaptureImpl(renderer, globalConn, resolution, IncludeBiomes, IncludeEmpire, IncludeWatchtowers,
                WatchtowerMarkerStyle, WatchtowerDotColor, WatchtowerMarkerSize, out texture, out error);
#else
            texture = null;
            error = "Preview only available in the Editor.";
            return false;
#endif
        }

#if UNITY_EDITOR
        private const string MiniWatchtowerSpritePath = "Assets/_Project/StaticAssets/_AddressedAssets/Sprites/Randy UI/Map/";
        private const string IconFontRegularPath = "Assets/_Project/StaticAssets/Resources/Fonts/Icons/Icons SDF.asset";
        private const string IconFontBoldPath = "Assets/_Project/StaticAssets/Resources/Fonts/Icons/Icons-Dilated SDF.asset";
        private const uint WatchtowerGlyphChar = 0xC7;

        private static readonly Color TintIndigo = new(0.23f, 0.23f, 0.54f, 1f);
        private static readonly Color TintAzure = new(0.29f, 0.56f, 0.85f, 1f);

        private static readonly int DataTextureProperty = Shader.PropertyToID("_DataTexture");
        private static readonly int SecondaryDataTextureProperty = Shader.PropertyToID("_SecondaryDataTexture");
        private static readonly int EmpireIDLowTextureProperty = Shader.PropertyToID("_EmpireIDLowTex");
        private static readonly int EmpireIDHighTextureProperty = Shader.PropertyToID("_EmpireIDHighTex");
        private static readonly int FillOpacityProperty = Shader.PropertyToID("_FillOpacity");

        private void PerformExportImpl(Action<string> statusCallback)
        {
            var renderer = GlobalWorldMapRenderer.Instance;
            var globalConn = T_WorldControllerConnection.GlobalConnection;
            var dir = Path.Combine(Application.dataPath, "..", OutputDirectory);

            void Status(string s) => statusCallback?.Invoke(s);

            if (ExportLayersSeparately)
            {
                var paths = new List<string>();

                if (IncludeBiomes)
                {
                    Status("Exporting biomes...");
                    if (CaptureImpl(renderer, globalConn, Resolution, true, false, false, WatchtowerMarkerStyle, WatchtowerDotColor, WatchtowerMarkerSize, out var tex, out var err))
                    {
                        var p = ExportToPng(tex, dir, "worldmap_biomes.png");
                        if (!string.IsNullOrEmpty(p)) paths.Add(p);
                        Object.DestroyImmediate(tex);
                    }
                    else { Status($"Error: {err}"); return; }
                }

                if (IncludeEmpire)
                {
                    Status("Exporting empire...");
                    if (CaptureImpl(renderer, globalConn, Resolution, false, true, false, WatchtowerMarkerStyle, WatchtowerDotColor, WatchtowerMarkerSize, out var tex, out var err))
                    {
                        var p = ExportToPng(tex, dir, "worldmap_empire.png");
                        if (!string.IsNullOrEmpty(p)) paths.Add(p);
                        Object.DestroyImmediate(tex);
                    }
                    else { Status($"Error: {err}"); return; }
                }

                if (IncludeWatchtowerOutlines)
                {
                    Status("Exporting watchtower outlines...");
                    if (CaptureWatchtowerOutlinesImpl(renderer, globalConn, Resolution, WatchtowerOutlineColor, out var tex, out var err))
                    {
                        var p = ExportToPng(tex, dir, "worldmap_watchtower_outlines.png");
                        if (!string.IsNullOrEmpty(p)) paths.Add(p);
                        Object.DestroyImmediate(tex);
                    }
                    else { Status($"Error: {err}"); return; }
                }

                if (IncludeWatchtowers)
                {
                    Status("Exporting watchtower markers...");
                    if (CaptureImpl(renderer, globalConn, Resolution, false, false, true, WatchtowerMarkerStyle, WatchtowerDotColor, WatchtowerMarkerSize, out var tex, out var err))
                    {
                        var p = ExportToPng(tex, dir, "worldmap_watchtowers.png");
                        if (!string.IsNullOrEmpty(p)) paths.Add(p);
                        Object.DestroyImmediate(tex);
                    }
                    else { Status($"Error: {err}"); return; }
                }

                Status(paths.Count > 0 ? $"Exported {paths.Count} file(s)" : "No files exported.");
                if (paths.Count > 0) EditorUtility.RevealInFinder(paths[0]);
            }
            else
            {
                Status("Exporting...");
                var hasBiomesOrEmpire = IncludeBiomes || IncludeEmpire || IncludeWatchtowers;
                Texture2D baseTexture = null;

                if (hasBiomesOrEmpire)
                {
                    var ok = CaptureImpl(renderer, globalConn, Resolution, IncludeBiomes, IncludeEmpire, IncludeWatchtowers,
                        WatchtowerMarkerStyle, WatchtowerDotColor, WatchtowerMarkerSize, out baseTexture, out var error);
                    if (!ok) { Status($"Error: {error}"); return; }
                }

                if (IncludeWatchtowerOutlines)
                {
                    if (CaptureWatchtowerOutlinesImpl(renderer, globalConn, Resolution, WatchtowerOutlineColor, out var outlineTex, out var outlineErr))
                    {
                        if (baseTexture != null) { CompositeTextures(baseTexture, outlineTex); Object.DestroyImmediate(outlineTex); }
                        else baseTexture = outlineTex;
                    }
                    else { Status($"Error: {outlineErr}"); if (baseTexture != null) Object.DestroyImmediate(baseTexture); return; }
                }

                if (baseTexture == null) { Status("No layers enabled."); return; }

                var name = "worldmap";
                if (IncludeBiomes) name += "_biomes";
                if (IncludeEmpire) name += "_empire";
                if (IncludeWatchtowerOutlines) name += "_outlines";
                if (IncludeWatchtowers) name += "_watchtowers";
                name += ".png";

                var path = ExportToPng(baseTexture, dir, name);
                Object.DestroyImmediate(baseTexture);
                if (!string.IsNullOrEmpty(path)) { Status($"Exported: {path}"); EditorUtility.RevealInFinder(path); }
                else Status("Export failed.");
            }
        }

        private static string ExportToPng(Texture2D texture, string directory, string fileName)
        {
            if (texture == null || string.IsNullOrEmpty(directory)) return null;
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, fileName);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            return path;
        }

        private static bool CaptureImpl(GlobalWorldMapRenderer renderer, Global.DbConnection globalConn, int resolution,
            bool includeBiomes, bool includeEmpire, bool includeWatchtowers,
            WatchtowerMarkerStyle markerStyle, Color dotColor, float markerSize,
            out Texture2D texture, out string error)
        {
            texture = null;
            error = null;

            if (includeBiomes || includeEmpire)
            {
                if (renderer == null) { error = "GlobalWorldMapRenderer is null"; return false; }
                if (renderer.TerrainMapData == null || renderer.TerrainMapData.Hexes == null || renderer.TerrainMapData.Hexes.Count == 0)
                { error = "Terrain map data not loaded."; return false; }
            }
            if (!includeBiomes && !includeEmpire && !includeWatchtowers) { error = "At least one layer must be enabled."; return false; }
            if (includeWatchtowers && globalConn == null) { error = "Global connection required for watchtower layer."; return false; }

            Texture2D result = null;
            if (includeBiomes || includeEmpire)
            {
                var rt = RenderToTexture(renderer, resolution, terrain: includeBiomes, empire: includeEmpire, out error);
                if (rt == null) return false;
                result = ToTexture2D(rt);
                Object.DestroyImmediate(rt);
            }
            else
            {
                result = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false);
                var clear = new Color[resolution * resolution];
                for (var i = 0; i < clear.Length; i++) clear[i] = Color.clear;
                result.SetPixels(clear);
                result.Apply();
            }

            if (includeWatchtowers && globalConn != null && renderer != null)
            {
                if (markerStyle == WatchtowerMarkerStyle.Dot)
                    CompositeWatchtowerDots(result, globalConn, renderer, resolution, dotColor, markerSize);
                else
                    CompositeWatchtowerIcons(result, globalConn, renderer, resolution, markerSize);
            }

            texture = result;
            return true;
        }

        private static bool CaptureWatchtowerOutlinesImpl(GlobalWorldMapRenderer renderer, Global.DbConnection globalConn,
            int resolution, Color outlineColor, out Texture2D texture, out string error)
        {
            texture = null;
            error = null;
            if (renderer == null) { error = "GlobalWorldMapRenderer is null"; return false; }
            var empireRend = renderer.EmpireRend_Data;
            if (empireRend == null) { error = "EmpireRend_Data is null"; return false; }
            if (globalConn == null) { error = "Global connection required for watchtower outlines."; return false; }

            var chunkToWatchtower = new Dictionary<Vector2Int, ulong>();
            foreach (var ecs in globalConn.Db.EmpireChunkState.Iter())
            {
                if (ecs.WatchtowerEntityId == 0) continue;
                var coord = TerrainChunkState.ChunkCoordinatesFromChunkIndex(ecs.ChunkIndex);
                chunkToWatchtower[new Vector2Int(coord.X, coord.Z)] = ecs.WatchtowerEntityId;
            }
            if (chunkToWatchtower.Count == 0) { error = "No watchtower territory data found."; return false; }

            const int megaHexesPerChunk = 10;
            var worldSize = TerrainChunkState.MaxNumChunkWidth;
            var megaHexWidth = worldSize * megaHexesPerChunk;
            var arraySize = megaHexWidth * megaHexWidth;
            var primaryPixels = new Color32[arraySize];
            var secondaryPixels = new Color32[arraySize];
            var lowIDPixels = new Color32[arraySize];
            var highIDPixels = new Color32[arraySize];
            var outlineColor32 = (Color32)outlineColor;
            const float oneDivSqrt3Div2 = 1.1547005383792517f;
            var arrayIndex = 0;
            for (var x = 0; x < megaHexWidth; x++)
            {
                for (var z = 0; z < megaHexWidth; z++)
                {
                    var newX = z;
                    var newZ = x;
                    var u = Mathf.Clamp01((newX + 0.5f) / megaHexWidth);
                    var v = Mathf.Clamp01((newZ + 0.5f) / megaHexWidth * oneDivSqrt3Div2);
                    var chunkX = Mathf.Clamp((int)(u * worldSize), 0, worldSize - 1);
                    var chunkZ = Mathf.Clamp((int)(v * worldSize), 0, worldSize - 1);
                    ulong watchtowerId = 0;
                    chunkToWatchtower.TryGetValue(new Vector2Int(chunkX, chunkZ), out watchtowerId);
                    var low = (uint)(watchtowerId & 0xFFFFFFFF);
                    var high = (uint)(watchtowerId >> 32);
                    lowIDPixels[arrayIndex] = new Color32((byte)(low & 0xFF), (byte)((low >> 8) & 0xFF), (byte)((low >> 16) & 0xFF), (byte)((low >> 24) & 0xFF));
                    highIDPixels[arrayIndex] = new Color32((byte)(high & 0xFF), (byte)((high >> 8) & 0xFF), (byte)((high >> 16) & 0xFF), (byte)((high >> 24) & 0xFF));
                    primaryPixels[arrayIndex] = watchtowerId > 0 ? outlineColor32 : new Color32(0, 0, 0, 0);
                    secondaryPixels[arrayIndex] = watchtowerId > 0 ? outlineColor32 : new Color32(0, 0, 0, 0);
                    arrayIndex++;
                }
            }

            Texture2D CreateTex(Color32[] pixels)
            {
                var tex = new Texture2D(megaHexWidth, megaHexWidth, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                tex.SetPixelData(pixels, 0);
                tex.Apply(false, false);
                return tex;
            }
            var tmpPrimary = CreateTex(primaryPixels);
            var tmpSecondary = CreateTex(secondaryPixels);
            var tmpLowID = CreateTex(lowIDPixels);
            var tmpHighID = CreateTex(highIDPixels);
            var savedBlock = new MaterialPropertyBlock();
            empireRend.GetPropertyBlock(savedBlock);
            var watchtowerBlock = new MaterialPropertyBlock();
            empireRend.GetPropertyBlock(watchtowerBlock);
            watchtowerBlock.SetTexture(DataTextureProperty, tmpPrimary);
            watchtowerBlock.SetTexture(SecondaryDataTextureProperty, tmpSecondary);
            watchtowerBlock.SetTexture(EmpireIDLowTextureProperty, tmpLowID);
            watchtowerBlock.SetTexture(EmpireIDHighTextureProperty, tmpHighID);
            watchtowerBlock.SetFloat(FillOpacityProperty, 0f);
            empireRend.SetPropertyBlock(watchtowerBlock);
            try
            {
                var rt = RenderToTexture(renderer, resolution, terrain: false, empire: true, out error);
                if (rt == null) return false;
                texture = ToTexture2D(rt);
                Object.DestroyImmediate(rt);
                return true;
            }
            finally
            {
                empireRend.SetPropertyBlock(savedBlock);
                Object.DestroyImmediate(tmpPrimary);
                Object.DestroyImmediate(tmpSecondary);
                Object.DestroyImmediate(tmpLowID);
                Object.DestroyImmediate(tmpHighID);
            }
        }

        private static RenderTexture RenderToTexture(GlobalWorldMapRenderer renderer, int resolution, bool terrain, bool empire, out string error)
        {
            error = null;
            var terrainRend = renderer.TerrainRend_Data;
            var resourceRend = renderer.ResourceRend_Data;
            var empireRend = renderer.EmpireRend_Data;
            var exploredRend = renderer.ExploredRend;
            var gridRend = renderer.ChunkGridRend;
            if (terrainRend == null) { error = "TerrainRend_Data is null"; return null; }
            var terrainWasEnabled = terrainRend.enabled;
            var resourceWasEnabled = resourceRend != null && resourceRend.enabled;
            var empireWasEnabled = empireRend != null && empireRend.enabled;
            var exploredWasEnabled = exploredRend != null && exploredRend.enabled;
            var gridWasEnabled = gridRend != null && gridRend.enabled;
            try
            {
                terrainRend.enabled = terrain;
                if (resourceRend != null) resourceRend.enabled = false;
                if (empireRend != null) empireRend.enabled = empire;
                if (exploredRend != null) exploredRend.enabled = false;
                if (gridRend != null) gridRend.enabled = false;
                var mapScale = renderer.transform.localScale.x;
                var mapCenter = renderer.transform.position;
                var camGo = new GameObject("MapExportCamera");
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = mapScale / 2f;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 1000f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.clear;
                cam.transform.position = mapCenter + Vector3.up * 500f;
                cam.transform.LookAt(mapCenter);
                cam.cullingMask = ~0;
                var rt = new RenderTexture(resolution, resolution, 24, RenderTextureFormat.ARGB32);
                rt.Create();
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = null;
                Object.DestroyImmediate(camGo);
                return rt;
            }
            finally
            {
                terrainRend.enabled = terrainWasEnabled;
                if (resourceRend != null) resourceRend.enabled = resourceWasEnabled;
                if (empireRend != null) empireRend.enabled = empireWasEnabled;
                if (exploredRend != null) exploredRend.enabled = exploredWasEnabled;
                if (gridRend != null) gridRend.enabled = gridWasEnabled;
            }
        }

        private static Texture2D ToTexture2D(RenderTexture rt)
        {
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            return tex;
        }

        private static void CompositeWatchtowerIcons(Texture2D target, Global.DbConnection globalConn, GlobalWorldMapRenderer renderer, int imageSize, float sizeScale)
        {
            const string spritePath = MiniWatchtowerSpritePath;
            var outerStroke = AssetDatabase.LoadAssetAtPath<Texture2D>(spritePath + "map-marker-watchtower-container-stroke-outer.png");
            var innerStroke = AssetDatabase.LoadAssetAtPath<Texture2D>(spritePath + "map-marker-watchtower-container-stroke-inner.png");
            var fill = AssetDatabase.LoadAssetAtPath<Texture2D>(spritePath + "map-marker-watchtower-fill.png");
            var colorPrimary = AssetDatabase.LoadAssetAtPath<Texture2D>(spritePath + "map-marker-watchtower-color-primary.png");
            var colorSecondary = AssetDatabase.LoadAssetAtPath<Texture2D>(spritePath + "map-marker-watchtower-color-secondary.png");
            if (outerStroke == null || innerStroke == null || fill == null || colorPrimary == null || colorSecondary == null)
            { Debug.LogWarning("[WorldMapExporter] Could not load watchtower sprite layers from: " + spritePath); return; }
            var aspect = (float)outerStroke.width / outerStroke.height;
            var chunkPixelSize = (float)imageSize / TerrainChunkState.MaxNumChunkWidth;
            var iconH = Mathf.Max(8, Mathf.RoundToInt(chunkPixelSize * 0.6f * sizeScale));
            var iconW = Mathf.Max(4, Mathf.RoundToInt(iconH * aspect));
            var outerPixels = GetReadablePixels(outerStroke, iconW, iconH);
            var innerPixels = GetReadablePixels(innerStroke, iconW, iconH);
            var fillPixels = GetReadablePixels(fill, iconW, iconH);
            var primaryPixels = GetReadablePixels(colorPrimary, iconW, iconH);
            var secondaryPixels = GetReadablePixels(colorSecondary, iconW, iconH);
            if (outerPixels == null || innerPixels == null || fillPixels == null || primaryPixels == null || secondaryPixels == null) return;
            var glyphSize = Mathf.Max(4, Mathf.RoundToInt(iconW * 0.7f));
            var glyphOutline = RasterizeSdfGlyph(IconFontBoldPath, WatchtowerGlyphChar, glyphSize, TintIndigo);
            var glyphFill = RasterizeSdfGlyph(IconFontRegularPath, WatchtowerGlyphChar, glyphSize, Color.white);
            var empireColors = new Dictionary<ulong, (Color32 c1, Color32 c2)>();
            var targetPixels = target.GetPixels(0, 0, target.width, target.height);
            var projectWorldToPixel = GetWorldToPixelProjector(renderer, imageSize);
            foreach (var node in globalConn.Db.EmpireNodeState.Iter())
            {
                SmallHexTile tile = node.Location;
                var worldPos = tile.ToCenterPosition();
                var pixel = projectWorldToPixel(worldPos);
                var px = (int)pixel.x - iconW / 2;
                var py = (int)pixel.y - iconH / 2;
                var (empC1, empC2) = GetEmpireColors(globalConn, empireColors, node.EmpireEntityId);
                var composited = CompositeIconLayers(iconW, iconH, outerPixels, TintIndigo, innerPixels, Color.white, fillPixels, TintAzure, primaryPixels, empC1, secondaryPixels, empC2);
                if (glyphOutline != null && glyphFill != null)
                {
                    var glyphOffX = (iconW - glyphSize) / 2;
                    var glyphOffY = (iconH - glyphSize) / 2;
                    OverlayGlyphOnIcon(composited, iconW, iconH, glyphOutline, glyphSize, glyphOffX, glyphOffY);
                    OverlayGlyphOnIcon(composited, iconW, iconH, glyphFill, glyphSize, glyphOffX, glyphOffY);
                }
                BlitIconIntoPixels(targetPixels, target.width, target.height, composited, iconW, iconH, px, py);
            }
            target.SetPixels(0, 0, target.width, target.height, targetPixels);
            target.Apply();
        }

        private static void OverlayGlyphOnIcon(Color[] iconPixels, int iconW, int iconH, Color[] glyphPixels, int glyphSize, int offsetX, int offsetY)
        {
            for (var gy = 0; gy < glyphSize; gy++)
                for (var gx = 0; gx < glyphSize; gx++)
                {
                    var ix = offsetX + gx;
                    var iy = offsetY + gy;
                    if (ix < 0 || ix >= iconW || iy < 0 || iy >= iconH) continue;
                    var src = glyphPixels[gy * glyphSize + gx];
                    if (src.a < 0.01f) continue;
                    iconPixels[iy * iconW + ix] = BlendOver(iconPixels[iy * iconW + ix], src);
                }
        }

        private static Color[] RasterizeSdfGlyph(string fontPath, uint unicode, int size, Color color)
        {
            var fontAsset = AssetDatabase.LoadAssetAtPath<FontAsset>(fontPath);
            if (fontAsset == null) { Debug.LogWarning($"[WorldMapExporter] Could not load font: {fontPath}"); return null; }
            Character glyphChar = null;
            foreach (var c in fontAsset.characterTable)
                if (c.unicode == unicode) { glyphChar = c; break; }
            if (glyphChar == null) { Debug.LogWarning($"[WorldMapExporter] Glyph 0x{unicode:X} not found"); return null; }
            var glyph = glyphChar.glyph;
            var glyphRect = glyph.glyphRect;
            var atlasTextures = fontAsset.atlasTextures;
            if (atlasTextures == null || atlasTextures.Length == 0) return null;
            var atlas = atlasTextures[glyph.atlasIndex];
            var readableAtlas = GetReadableTexture(atlas);
            if (readableAtlas == null) return null;
            var atlasW = readableAtlas.width;
            var atlasH = readableAtlas.height;
            var atlasPixels = readableAtlas.GetPixels();
            Object.DestroyImmediate(readableAtlas);
            var glyphW = glyphRect.width;
            var glyphH = glyphRect.height;
            if (glyphW <= 0 || glyphH <= 0) return null;
            var result = new Color[size * size];
            var scaleX = (float)glyphW / size;
            var scaleY = (float)glyphH / size;
            for (var py = 0; py < size; py++)
                for (var px = 0; px < size; px++)
                {
                    var srcX = glyphRect.x + (px + 0.5f) * scaleX;
                    var srcY = glyphRect.y + (py + 0.5f) * scaleY;
                    var ix = Mathf.Clamp(Mathf.FloorToInt(srcX), 0, atlasW - 1);
                    var iy = Mathf.Clamp(Mathf.FloorToInt(srcY), 0, atlasH - 1);
                    var sdfValue = atlasPixels[iy * atlasW + ix].a;
                    var spread = Mathf.Max(2f * scaleX / glyphW * 0.5f, 0.02f);
                    var alpha = Mathf.SmoothStep(0f, 1f, (sdfValue - 0.5f + spread) / (2f * spread));
                    result[py * size + px] = new Color(color.r, color.g, color.b, color.a * alpha);
                }
            return result;
        }

        private static Texture2D GetReadableTexture(Texture src)
        {
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            Graphics.Blit(src, rt);
            var readable = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
            readable.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
            readable.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            return readable;
        }

        private static void CompositeWatchtowerDots(Texture2D target, Global.DbConnection globalConn, GlobalWorldMapRenderer renderer, int imageSize, Color dotColor, float sizeScale)
        {
            var chunkPixelSize = (float)imageSize / TerrainChunkState.MaxNumChunkWidth;
            var dotRadius = Mathf.Max(2, Mathf.RoundToInt(chunkPixelSize * 0.15f * sizeScale));
            var radiusSq = dotRadius * dotRadius;
            var targetPixels = target.GetPixels(0, 0, target.width, target.height);
            var w = target.width;
            var h = target.height;
            var projectWorldToPixel = GetWorldToPixelProjector(renderer, imageSize);
            foreach (var node in globalConn.Db.EmpireNodeState.Iter())
            {
                SmallHexTile tile = node.Location;
                var worldPos = tile.ToCenterPosition();
                var pixel = projectWorldToPixel(worldPos);
                var cx = Mathf.RoundToInt(pixel.x);
                var cy = Mathf.RoundToInt(pixel.y);
                for (var dy = -dotRadius; dy <= dotRadius; dy++)
                    for (var dx = -dotRadius; dx <= dotRadius; dx++)
                    {
                        if (dx * dx + dy * dy > radiusSq) continue;
                        var px = cx + dx;
                        var py = cy + dy;
                        if (px < 0 || px >= w || py < 0 || py >= h) continue;
                        var dist = Mathf.Sqrt(dx * dx + dy * dy);
                        var alpha = Mathf.Clamp01(dotRadius - dist);
                        var src = new Color(dotColor.r, dotColor.g, dotColor.b, dotColor.a * alpha);
                        var idx = py * w + px;
                        targetPixels[idx] = BlendOver(targetPixels[idx], src);
                    }
            }
            target.SetPixels(0, 0, w, h, targetPixels);
            target.Apply();
        }

        private static (Color32 c1, Color32 c2) GetEmpireColors(Global.DbConnection conn, Dictionary<ulong, (Color32, Color32)> cache, ulong empireEntityId)
        {
            if (empireEntityId == 0) return (TintAzure, TintAzure);
            if (cache.TryGetValue(empireEntityId, out var cached)) return cached;
            var emblem = conn.Db.EmpireEmblemState.EntityId.Find(empireEntityId);
            if (emblem != null)
            {
                var c1raw = conn.Db.EmpireColorDesc.Id.Find(emblem.Color1Id)?.ColorArgb;
                var c2raw = conn.Db.EmpireColorDesc.Id.Find(emblem.Color2Id)?.ColorArgb;
                if (c1raw != null && c2raw != null)
                {
                    var result = (c1raw.Value.ToColorARGB(), c2raw.Value.ToColorARGB());
                    cache[empireEntityId] = result;
                    return result;
                }
            }
            var hash = empireEntityId * 2654435761ul;
            var h = (float)((hash % 360ul) / 360.0);
            var s = 0.6f + ((hash >> 10) % 40) / 100f;
            var v = 0.7f + ((hash >> 20) % 30) / 100f;
            var fc1 = Color.HSVToRGB(h, s, v);
            var fc2 = Color.HSVToRGB((h + 0.1f) % 1f, s * 0.8f, v * 0.9f);
            var fallback = ((Color32)fc1, (Color32)fc2);
            cache[empireEntityId] = fallback;
            return fallback;
        }

        private static Color[] CompositeIconLayers(int width, int height, Color[] layer0, Color tint0, Color[] layer1, Color tint1, Color[] layer2, Color tint2, Color[] layer3, Color tint3, Color[] layer4, Color tint4)
        {
            var result = new Color[width * height];
            for (var i = 0; i < result.Length; i++)
            {
                var dst = new Color(0, 0, 0, 0);
                dst = BlendOver(dst, TintPixel(layer0[i], tint0));
                dst = BlendOver(dst, TintPixel(layer1[i], tint1));
                dst = BlendOver(dst, TintPixel(layer2[i], tint2));
                dst = BlendOver(dst, TintPixel(layer3[i], tint3));
                dst = BlendOver(dst, TintPixel(layer4[i], tint4));
                result[i] = dst;
            }
            return result;
        }

        private static Color TintPixel(Color pixel, Color tint) => new Color(pixel.r * tint.r, pixel.g * tint.g, pixel.b * tint.b, pixel.a * tint.a);

        private static Color BlendOver(Color dst, Color src)
        {
            if (src.a < 0.001f) return dst;
            var outA = src.a + dst.a * (1f - src.a);
            if (outA < 0.001f) return new Color(0, 0, 0, 0);
            var outR = (src.r * src.a + dst.r * dst.a * (1f - src.a)) / outA;
            var outG = (src.g * src.a + dst.g * dst.a * (1f - src.a)) / outA;
            var outB = (src.b * src.a + dst.b * dst.a * (1f - src.a)) / outA;
            return new Color(outR, outG, outB, outA);
        }

        /// <summary>Maps world position (x,z) to pixel. Uses same transform as RenderToTexture camera: quad spans mapCenter ± mapScale/2.</summary>
        private static Func<Vector3, Vector2> GetWorldToPixelProjector(GlobalWorldMapRenderer renderer, int imageSize)
        {
            var mapScale = renderer.transform.localScale.x;
            var mapCenter = renderer.transform.position;
            return worldPos =>
            {
                var u = (worldPos.x - mapCenter.x + mapScale / 2f) / mapScale;
                var v = (worldPos.z - mapCenter.z + mapScale / 2f) / mapScale;
                return new Vector2(u * imageSize, v * imageSize);
            };
        }

        private static void BlitIconIntoPixels(Color[] targetPixels, int targetWidth, int targetHeight, Color[] iconPixels, int iconW, int iconH, int dstX, int dstY)
        {
            for (var dy = 0; dy < iconH; dy++)
                for (var dx = 0; dx < iconW; dx++)
                {
                    var tx = dstX + dx;
                    var ty = dstY + dy;
                    if (tx < 0 || tx >= targetWidth || ty < 0 || ty >= targetHeight) continue;
                    var srcColor = iconPixels[dy * iconW + dx];
                    if (srcColor.a < 0.01f) continue;
                    var dstIdx = ty * targetWidth + tx;
                    targetPixels[dstIdx] = Color.Lerp(targetPixels[dstIdx], srcColor, srcColor.a);
                }
        }

        private static Color[] GetReadablePixels(Texture2D tex, int width, int height)
        {
            if (tex == null) return null;
            var rt = RenderTexture.GetTemporary(width, height);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            Graphics.Blit(tex, rt);
            var readable = new Texture2D(width, height);
            readable.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            readable.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var pixels = readable.GetPixels();
            Object.DestroyImmediate(readable);
            return pixels;
        }

        private static void CompositeTextures(Texture2D baseTexture, Texture2D overlay)
        {
            var basePixels = baseTexture.GetPixels();
            var overlayPixels = overlay.GetPixels();
            var count = Mathf.Min(basePixels.Length, overlayPixels.Length);
            for (var i = 0; i < count; i++)
            {
                var src = overlayPixels[i];
                if (src.a < 0.01f) continue;
                basePixels[i] = Color.Lerp(basePixels[i], src, src.a);
            }
            baseTexture.SetPixels(basePixels);
            baseTexture.Apply();
        }
#endif
    }
}
