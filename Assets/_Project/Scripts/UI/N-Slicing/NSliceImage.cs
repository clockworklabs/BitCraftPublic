using UnityEngine;
using UnityEngine.UI;

namespace BitCraft.NSlicing
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class NSliceImage : MaskableGraphic
    {
        [SerializeField]
        private NSliceSprite _sprite;
        public NSliceSprite Sprite
        {
            get => _sprite;
            set
            {
                _sprite = value;
                SetVerticesDirty();
                SetMaterialDirty();
            }
        }

        public override Texture mainTexture
        {
            get
            {
                if (Sprite == null || Sprite.Texture == null || !Sprite.Valid)
                {
                    return s_WhiteTexture;
                }

                return Sprite.Texture;
            }
        }

        private CanvasScaler _canvasScaler;
        private CanvasScaler CanvasScaler
        {
            get
            {
                if (_canvasScaler == null)
                {
                    _canvasScaler = canvas.GetComponent<CanvasScaler>();
                }

                return _canvasScaler;
            }
        }
        private float ReferencePixelsPerUnit => CanvasScaler != null ? CanvasScaler.referencePixelsPerUnit : 100;

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            SetVerticesDirty();
            SetMaterialDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            // Clear vertex helper to reset vertices, indices etc.
            vh.Clear();

            var rectSize = rectTransform.rect.size;

            // Bottom left corner of the full RectTransform of our UI element
            var bottomLeftCorner = -rectTransform.pivot * rectSize;

            var valid = Sprite != null && Sprite.Valid;
            if (valid)
            {
                var pixelsPerUnitInv = 1 / (ReferencePixelsPerUnit / Sprite.PixelsPerUnit);

                var texture = mainTexture as Texture2D;
                var textureWidth = (float)texture.width;
                var textureHeight = (float)texture.height;

                var fixedWidth = 0f;
                for (int i = 1, n = Sprite.HCount; i < n; i += 2)
                {
                    fixedWidth += Sprite.GetH(i) - Sprite.GetH(i - 1);
                }
                fixedWidth *= pixelsPerUnitInv;
                var validHorizontal = fixedWidth < rectSize.x;

                var fixedHeight = 0f;
                for (int i = 1, n = Sprite.VCount; i < n; i += 2)
                {
                    fixedHeight += Sprite.GetV(i) - Sprite.GetV(i - 1);
                }
                fixedHeight *= pixelsPerUnitInv;
                var validVertical = fixedHeight < rectSize.y;

                var stretchWidth = validHorizontal ? (rectSize.x - fixedWidth) / (Sprite.HCount / 2 - 1) : 0;
                var stretchHeight = validVertical ? (rectSize.y - fixedHeight) / (Sprite.VCount / 2 - 1) : 0;

                var y = bottomLeftCorner.y;
                for (int j = 0, m = Sprite.VCount; j < m; j++)
                {
                    var v = Sprite.GetV(j) / textureHeight;

                    if (j > 0)
                    {
                        if (Sprite.VCount > 2)
                        {
                            if (j % 2 == 0)
                            {
                                y += stretchHeight;
                            }
                            else
                            {
                                var sliceSize = Sprite.GetV(j) - Sprite.GetV(j - 1);
                                y += validVertical
                                    ? sliceSize * pixelsPerUnitInv
                                    : sliceSize / fixedHeight * rectSize.y;
                            }
                        }
                        else
                        {
                            y = bottomLeftCorner.y + v * rectSize.y;
                        }
                    }

                    var x = bottomLeftCorner.x;
                    for (int i = 0, n = Sprite.HCount; i < n; i++)
                    {
                        var u = Sprite.GetH(i) / textureWidth;

                        if (i > 0)
                        {
                            if (Sprite.HCount > 2)
                            {
                                if (i % 2 == 0)
                                {
                                    x += stretchWidth;
                                }
                                else
                                {
                                    var sliceSize = Sprite.GetH(i) - Sprite.GetH(i - 1);
                                    x += validHorizontal
                                        ? sliceSize * pixelsPerUnitInv
                                        : sliceSize / fixedWidth * rectSize.x;
                                }
                            }
                            else
                            {
                                x = bottomLeftCorner.x + u * rectSize.x;
                            }
                        }

                        var uv = new Vector2(u, v);

                        var pos = new Vector2(x, y);

                        vh.AddVert(new UIVertex
                        {
                            color = color,
                            position = pos,
                            uv0 = uv
                        });

                        if (i > 0 && j > 0)
                        {
                            var index = n * j + i;

                            vh.AddTriangle(index - n - 1, index - 1, index);
                            vh.AddTriangle(index - n - 1, index, index - n);
                        }
                    }
                }
            }
            else
            {
                vh.AddVert(new UIVertex
                {
                    color = color,
                    position = bottomLeftCorner,
                    uv0 = new Vector2()
                });
                vh.AddVert(new UIVertex
                {
                    color = color,
                    position = bottomLeftCorner + new Vector2(0, rectSize.y),
                    uv0 = new Vector2(0, 1)
                });
                vh.AddVert(new UIVertex
                {
                    color = color,
                    position = bottomLeftCorner + rectSize,
                    uv0 = new Vector2(1, 1)
                });
                vh.AddVert(new UIVertex
                {
                    color = color,
                    position = bottomLeftCorner + new Vector2(rectSize.x, 0),
                    uv0 = new Vector2(1, 0)
                });

                vh.AddTriangle(0, 1, 2);
                vh.AddTriangle(0, 2, 3);
            }
        }
    }
}