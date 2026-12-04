// Based on https://github.com/STARasGAMES/tmpro-dynamic-data-cleaner

namespace BitCraft
{
    public class DynamicFontAssetAutoCleaner : UnityEditor.AssetModificationProcessor
    {
        static string[] OnWillSaveAssets(string[] paths)
        {
            foreach (var path in paths)
            {
                if (string.IsNullOrWhiteSpace(path) || !path.EndsWith(".asset")) continue;

                try
                {
                    var assetType = UnityEditor.AssetDatabase.GetMainAssetTypeAtPath(path);

                    // GetMainAssetTypeAtPath() sometimes returns null, for example, when path leads to .meta file
                    if (assetType == null) continue;

                    // TMP_FontAsset is not marked as sealed class, so also checking for subclasses just in case
                    if (assetType != typeof(UnityEngine.TextCore.Text.FontAsset) && !assetType.IsSubclassOf(typeof(UnityEngine.TextCore.Text.FontAsset))) continue;

                    // Loading the asset only when we sure it is a font asset
                    var fontAsset = UnityEditor.AssetDatabase.LoadMainAssetAtPath(path) as UnityEngine.TextCore.Text.FontAsset;

                    // Theoretically this case is not possible due to asset type check above, but to be on the safe side check for null
                    if (fontAsset == null) continue;

                    var isDynamic = fontAsset.atlasPopulationMode is UnityEngine.TextCore.Text.AtlasPopulationMode.Dynamic or UnityEngine.TextCore.Text.AtlasPopulationMode.DynamicOS;

                    if (!isDynamic) continue;

                    // UnityEngine.Debug.Log("Clearing font asset data at " + path);
                    fontAsset.ClearFontAssetData(setAtlasSizeToZero: true);
                }
                catch (System.Exception e)
                {
                    UnityEngine.Debug.LogException(e);
                    UnityEngine.Debug.LogError($"Something went wrong while clearing dynamic font data. For more info look at previous log message. Font asset path: '{path}'");
                }
            }

            return paths;
        }
    }
}