using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BitCraft.Multiplatform
{
    public class PlatformProvidersProcessor : IProcessSceneWithReport
    {
        public int callbackOrder { get; } = 1;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            var gameObjects = scene.GetRootGameObjects();
            foreach (var root in gameObjects)
            {
                UpdateReferences(root);
            }

            foreach (var root in gameObjects)
            {
                DeleteProviders(root);
            }
        }

        private static void UpdateReferences(GameObject gameObject)
        {
            var components = gameObject.GetComponents<Component>();

            foreach (var component in components)
            {
                if (component == null)
                {
                    continue;
                }

                var serObj = new SerializedObject(component);
                var prop = serObj.GetIterator();
                while (prop.NextVisible(true))
                {
                    if (prop.propertyType == SerializedPropertyType.ObjectReference)
                    {
                        if (prop.objectReferenceValue is IPlatformProvider<MonoBehaviour> provider)
                        {
                            var service = GetAvailableService(provider);
                            if (service == null)
                            {
                                throw new BuildFailedException("Service not provided");
                            }

                            prop.objectReferenceValue = service;
                            serObj.ApplyModifiedProperties();
                        }
                    }
                }
            }

            var transform = gameObject.transform;
            for (var i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                UpdateReferences(child.gameObject);
            }
        }

        private static void DeleteProviders(GameObject gameObject)
        {
            var components = gameObject.GetComponents<Component>();
            var count = 0;
            for (var i = components.Length - 1; i >= 0; i--)
            {
                var component = components[i];
                if (component is IPlatformProvider<MonoBehaviour>)
                {
                    Object.DestroyImmediate(component);
                    count++;
                }
            }

            var transform = gameObject.transform;
            if (count > 0 && transform.childCount == 0 && components.Length - count == 1)
            {
                Object.DestroyImmediate(gameObject);
            }
            else
            {
                for (var i = transform.childCount - 1; i >= 0; i--)
                {
                    var child = transform.GetChild(i);
                    DeleteProviders(child.gameObject);
                }
            }
        }

        private static MonoBehaviour GetAvailableService(IPlatformProvider<MonoBehaviour> provider)
        {
            foreach (var service in provider.Targets)
            {
                if (service != null)
                {
                    return service;
                }
            }

            return null;
        }
    }
}