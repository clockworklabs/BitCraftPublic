using UnityEngine;

namespace BitCraft.IconsTool
{
    public static class GameObjectExtensions
    {
        public static string GetGameObjectPath(this GameObject obj)
        {
            string path = "/" + obj.name;
            while (obj.transform.parent != null)
            {
                obj = obj.transform.parent.gameObject;
                path = "/" + obj.name + path;
            }
            return path;
        }

        public static string GetGameObjectPath2(GameObject obj)
        {
            string path = "/" + obj.name;
            while (obj.transform.parent != null)
            {
                obj = obj.transform.parent.gameObject;
                path = "/" + obj.name + path;
            }
            return path;
        }

        /// <summary>
        /// Tries to get a component of type T on this gameobject. If it's not found, then add a new instance of it and return that instead.
        /// </summary>
        public static T GetOrAddComponent<T>(this GameObject obj) where T : Component 
        {
            var component = obj.GetComponent<T>();
            if (component != null)
                return component;
            
            return obj.AddComponent<T>();
        }
    }
}