using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BitCraft.Multiplatform
{
    public class PlatformSpecificProcessor : IProcessSceneWithReport
    {
        public int callbackOrder { get; }

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            var platform = report != null ? (Platform)report.summary.platform : Multi.Platform;

            var gameObjects = scene.GetRootGameObjects();
            foreach (var root in gameObjects)
            {
                CheckGameObject(root.transform, platform);
            }
        }

        private void CheckGameObject(Transform transform, Platform platform)
        {
            var platformSpecific = transform.GetComponent<PlatformSpecific>();
            if (platformSpecific != null)
            {
                var destroyObject = (platformSpecific.Targets & platform) == 0;
                if (destroyObject)
                {
                    Object.DestroyImmediate(transform.gameObject);
                }
                else
                {
                    Object.DestroyImmediate(platformSpecific);
                }
            }
            else
            {
                for (var i = transform.childCount - 1; i >= 0; i--)
                {
                    var child = transform.GetChild(i);
                    CheckGameObject(child, platform);
                }
            }
        }
    }
}