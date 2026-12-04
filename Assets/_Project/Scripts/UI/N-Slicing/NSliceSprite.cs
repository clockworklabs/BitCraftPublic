using UnityEngine;

namespace BitCraft.NSlicing
{
    public class NSliceSprite : ScriptableObject
    {
        [SerializeField]
        private Texture2D _texture;
        public Texture2D Texture => _texture;

        [SerializeField]
        private float _pixelsPerUnit = 100;
        public float PixelsPerUnit => _pixelsPerUnit;

        [SerializeField]
        private int[] _hSlices;

        [SerializeField]
        private int[] _vSlices;

        public int HCount => _hSlices.Length;
        public int VCount => _vSlices.Length;

        public bool Valid => HCount > 1 && VCount > 1 && HCount % 2 == 0 && VCount % 2 == 0;

        public int GetH(int index) => _hSlices[index];
        public int GetV(int index) => _vSlices[index];

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Assets/Create/BitCraft/N-Slice")]
        public static void CreateNewAsset()
        {
            var selectedPath = UnityEditor.AssetDatabase.GetAssetPath(UnityEditor.Selection.activeObject);
            var selectedAssetType = UnityEditor.AssetDatabase.GetMainAssetTypeAtPath(selectedPath);
            if (selectedAssetType != typeof(Texture2D))
            {
                Debug.LogError("N-Slices can only be subassets of a Texture2D.");
                return;
            }

            var texture = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(selectedPath);

            var slashIndex = selectedPath.LastIndexOf('/');

            var parentDirectory = selectedPath.Substring(0, slashIndex);
            var parentName = selectedPath.Substring(slashIndex + 1, selectedPath.LastIndexOf('.') - slashIndex - 1);
            
            var sprite = CreateInstance<NSliceSprite>();
            sprite._texture = texture;
            
            var regularSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(selectedPath);
            if (regularSprite != null)
            {
                sprite._pixelsPerUnit = regularSprite.pixelsPerUnit;

                var rect = regularSprite.rect;
                var border = regularSprite.border;
                
                sprite._hSlices = new[] { Mathf.RoundToInt(rect.x), Mathf.RoundToInt(rect.x + border[0]), Mathf.RoundToInt(rect.x + border[2]), Mathf.RoundToInt(rect.x + rect.width) };
                sprite._vSlices = new[] { Mathf.RoundToInt(rect.y), Mathf.RoundToInt(rect.y + border[1]), Mathf.RoundToInt(rect.y + border[3]), Mathf.RoundToInt(rect.y + rect.height) };
            }
            else
            {
                sprite._hSlices = new[] { Mathf.RoundToInt(0), Mathf.RoundToInt(texture.width) };
                sprite._vSlices = new[] { Mathf.RoundToInt(0), Mathf.RoundToInt(texture.height) };
            }

            
            var path = $"{parentDirectory}/{parentName}-NSlice.asset";
            UnityEditor.AssetDatabase.CreateAsset(sprite, path);

            UnityEditor.AssetDatabase.ImportAsset(path);
        }
#endif
    }
}