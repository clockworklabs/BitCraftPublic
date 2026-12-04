using System.Collections.Generic;
using BitCraft.StaticData;
using UnityEngine;
using UnityEngine.TextCore.Text;

namespace BitCraft
{
    public static class EmpireEmblemMaterialCache
    {
        private static readonly Dictionary<ulong, EmpireEmblemMaterials> EmpireEmblemMaterialsByEmpireEntityId = new();

        #region Private Methods

        [RuntimeInitializeOnLoadMethod]
        private static void RuntimeInitializeOnLoad()
        {
            GameInitializer.OnFullyInitialized += Init;
        }

        private static void Init()
        {
            SpacetimeService.global.Db.EmpireEmblemState.OnUpdate += EmpireEmblemState_OnUpdate;
        }

        private static void EmpireEmblemState_OnUpdate(Global.EventContext eventContext, Global.EmpireEmblemState oldValue, Global.EmpireEmblemState newValue)
        {
            if (!EmpireEmblemMaterialsByEmpireEntityId.TryGetValue(newValue.EntityId, out var empireEmblemMaterial))
            {
                return;
            }

            if (oldValue.IconId != newValue.IconId)
            {
                empireEmblemMaterial.UpdateIcon(newValue.IconId);
            }

            if (oldValue.ShapeId != newValue.ShapeId)
            {
                empireEmblemMaterial.UpdateShape(newValue.ShapeId);
            }

            if (oldValue.Color1Id != newValue.Color1Id)
            {
                empireEmblemMaterial.UpdatePrimaryColor(newValue.Color1Id);
            }

            if (oldValue.Color2Id != newValue.Color2Id)
            {
                empireEmblemMaterial.UpdateSecondaryColor(newValue.Color2Id);
            }
        }

        #endregion

        #region Public Methods

        public static Material GetOrCreateMaterialInstance(FontAsset empireEmblemFont, Global.EmpireEmblemState empireEmblemState, Material prefabMaterial)
        {
            if (EmpireEmblemMaterialsByEmpireEntityId.TryGetValue(empireEmblemState.EntityId, out var empireEmblemMaterials))
            {
                return empireEmblemMaterials.GetOrCreateMaterialInstance(prefabMaterial);
            }

            empireEmblemMaterials = new EmpireEmblemMaterials(empireEmblemFont, empireEmblemState);
            EmpireEmblemMaterialsByEmpireEntityId.Add(empireEmblemState.EntityId, empireEmblemMaterials);

            return empireEmblemMaterials.GetOrCreateMaterialInstance(prefabMaterial);
        }

        #endregion

        #region Inner Types

        private class EmpireEmblemMaterials
        {
            private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
            private static readonly int IconTextureId = Shader.PropertyToID("_IconTexture");
            private static readonly int IconColorId = Shader.PropertyToID("_IconColor");
            private static readonly int ShapeTextureId = Shader.PropertyToID("_ShapeTexture");
            private static readonly int ShapeColorId = Shader.PropertyToID("_ShapeColor");

            private readonly Dictionary<Material, Material> _materialInstanceByPrefabMaterial = new();
            private readonly FontAsset _empireEmblemFont;
            private Color _baseColor;
            private Texture2D _iconTexture;
            private Color _iconColor;
            private Texture2D _shapeTexture;
            private Color _shapeColor;

            public EmpireEmblemMaterials(FontAsset empireEmblemFont, Global.EmpireEmblemState empireState)
            {
                _empireEmblemFont = empireEmblemFont;

                var iconDesc = SpacetimeService.conn.Db.EmpireIconDesc.Id.Find(empireState.IconId);
                var shapeDesc = SpacetimeService.conn.Db.EmpireIconDesc.Id.Find(empireState.ShapeId);
                var primaryColorDesc = SpacetimeService.conn.Db.EmpireColorDesc.Id.Find(empireState.Color1Id);
                var secondaryColorDesc = SpacetimeService.conn.Db.EmpireColorDesc.Id.Find(empireState.Color2Id);

                _baseColor = secondaryColorDesc?.Color2Argb?.ToColorARGB() ?? Color.clear;
                _iconTexture = GetTextureFromFont(iconDesc?.IconUnicode);
                _iconColor = primaryColorDesc?.ColorArgb.ToColorARGB() ?? Color.clear;
                _shapeTexture = GetTextureFromFont(shapeDesc?.IconUnicode);
                _shapeColor = secondaryColorDesc?.ColorArgb.ToColorARGB() ?? Color.black;
            }

            private Texture2D GetTextureFromFont(string unicode)
            {
                if (string.IsNullOrEmpty(unicode))
                {
                    return null;
                }

                if (!_empireEmblemFont.characterLookupTable.TryGetValue(StaticDataHelper.UnicodeStringToChar(unicode), out var tmpCharacter))
                {
                    Debug.LogError($"Unicode '{unicode}' not found in the font asset.");
                    return null;
                }

                var glyphRect = tmpCharacter.glyph.glyphRect;
                var iconWidth = glyphRect.width + _empireEmblemFont.atlasPadding * 2;
                var iconHeight = glyphRect.height + _empireEmblemFont.atlasPadding * 2;
                var iconPixels = _empireEmblemFont.atlasTexture.GetPixels(glyphRect.x - _empireEmblemFont.atlasPadding, glyphRect.y - _empireEmblemFont.atlasPadding, iconWidth, iconHeight);

                var texture = new Texture2D(iconWidth, iconHeight, TextureFormat.RGBA32, false);
                texture.SetPixels(iconPixels);
                texture.Apply();

                return texture;
            }

            public Material GetOrCreateMaterialInstance(Material prefabMaterial)
            {
                if (_materialInstanceByPrefabMaterial.TryGetValue(prefabMaterial, out var materialInstance))
                {
                    return materialInstance;
                }

                materialInstance = Object.Instantiate(prefabMaterial);
                materialInstance.SetColor(BaseColorId, _baseColor);
                materialInstance.SetTexture(IconTextureId, _iconTexture);
                materialInstance.SetColor(IconColorId, _iconColor);
                materialInstance.SetTexture(ShapeTextureId, _shapeTexture);
                materialInstance.SetColor(ShapeColorId, _shapeColor);
                _materialInstanceByPrefabMaterial.Add(prefabMaterial, materialInstance);

                return materialInstance;
            }

            public void UpdateIcon(int iconId)
            {
                _iconTexture = GetTextureFromFont(SpacetimeService.conn.Db.EmpireIconDesc.Id.Find(iconId)?.IconUnicode);

                foreach (var materialInstance in _materialInstanceByPrefabMaterial.Values)
                {
                    materialInstance.SetTexture(IconTextureId, _iconTexture);
                }
            }

            public void UpdateShape(int shapeId)
            {
                _shapeTexture = GetTextureFromFont(SpacetimeService.conn.Db.EmpireIconDesc.Id.Find(shapeId)?.IconUnicode);

                foreach (var materialInstance in _materialInstanceByPrefabMaterial.Values)
                {
                    materialInstance.SetTexture(ShapeTextureId, _shapeTexture);
                }
            }

            public void UpdatePrimaryColor(int colorId)
            {
                _iconColor = SpacetimeService.conn.Db.EmpireColorDesc.Id.Find(colorId)?.ColorArgb.ToColorARGB() ?? Color.black;

                foreach (var materialInstance in _materialInstanceByPrefabMaterial.Values)
                {
                    materialInstance.SetColor(IconColorId, _iconColor);
                }
            }

            public void UpdateSecondaryColor(int colorId)
            {
                var empireColorDesc = SpacetimeService.conn.Db.EmpireColorDesc.Id.Find(colorId);

                _shapeColor = empireColorDesc?.ColorArgb.ToColorARGB() ?? Color.clear;
                _baseColor = empireColorDesc?.Color2Argb?.ToColorARGB() ?? Color.clear;

                foreach (var materialInstance in _materialInstanceByPrefabMaterial.Values)
                {
                    materialInstance.SetColor(BaseColorId, _baseColor);
                    materialInstance.SetColor(ShapeColorId, _shapeColor);
                }
            }
        }

        #endregion
    }
}