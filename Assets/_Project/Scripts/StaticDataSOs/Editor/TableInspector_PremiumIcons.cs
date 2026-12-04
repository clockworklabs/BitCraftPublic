#if ODIN_INSPECTOR
using System.IO;
using System.Linq;
using BitCraft;
using Sirenix.OdinInspector;
using UnityEditor;

namespace BitCraft.StaticData
{
    public partial class TableInspector<TObj, TSats>
    {
        private bool IsCollectibleInspector => typeof(TObj) == typeof(Collectible);

        [Button("Upload Icons", ButtonHeight = 30, Icon = SdfIconType.CloudUpload)]
        [ShowIf("IsCollectibleInspector"), PropertyOrder(-1), HorizontalGroup("Buttons")]
        public void UploadCollectibleIcons()
        {
            var credPath = PremiumIconUploader.CredentialsFilePath;
            if (!File.Exists(credPath))
            {
                EditorUtility.DisplayDialog(
                    "Missing Credentials",
                    $"Credentials file not found. Create it from the .example.json template at:\n\n{credPath}",
                    "OK");
                return;
            }

            var ok = EditorUtility.DisplayDialog(
                "Upload Collectible Icons",
                "Upload icons to the production environment?",
                "Ok",
                "Cancel");

            if (!ok)
            {
                return;
            }

            // Manually change to staging for testing as needed
            var creds = PremiumIconUploader.LoadCredentials();
            var envConfig = creds.production;
            var envName = "Production";

            var confirmed = EditorUtility.DisplayDialog(
                $"Confirm Upload ({envName})",
                $"Upload collectible icons to:\nBucket: {envConfig.bucketName}\nService: {envConfig.serviceUrl}\nFolder: {envConfig.folderPath}",
                "Upload",
                "Cancel");

            if (!confirmed)
            {
                return;
            }

            var collectibles = _allEntries.OfType<Collectible>().ToList();
            var (uploaded, skipped, failed) = PremiumIconUploader.UploadIcons(collectibles, envConfig);

            EditorUtility.DisplayDialog(
                $"Upload Complete ({envName})",
                $"Uploaded: {uploaded}\nSkipped (no icon): {skipped}\nFailed: {failed}",
                "OK");
        }
    }
}
#endif