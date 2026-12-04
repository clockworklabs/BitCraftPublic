using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BitCraft.Multiplatform.TextMeshPro
{
    public class SceneProcessor : IProcessSceneWithReport
    {
        public int callbackOrder { get; } = 1;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null)
            {
                return;
            }

            var gameObjects = scene.GetRootGameObjects();
            foreach (var root in gameObjects)
            {
                DeleteEditorSetup(root);
            }
        }

        private static void DeleteEditorSetup(GameObject gameObject)
        {
            var components = gameObject.GetComponents<Component>();
            for (var i = components.Length - 1; i >= 0; i--)
            {
                var component = components[i];
                if (component is EditorStyleSheetSetup editorSetup)
                {
                    Object.DestroyImmediate(editorSetup);
                }
            }

            var transform = gameObject.transform;
            for (var i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                DeleteEditorSetup(child.gameObject);
            }
        }
    }
}