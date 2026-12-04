using UnityEditor;
using UnityEngine;

public class ColliderToFit : MonoBehaviour
{
    public static Bounds GetBounds(GameObject o, Bounds bounds, bool hasBounds = false)
    {
        for (var i = 0; i < o.transform.childCount; ++i)
        {
            var child = o.transform.GetChild(i);
            if (!child.gameObject.activeSelf)
            {
                continue;
            }

            var childRenderer = child.GetComponent<Renderer>();
            if (childRenderer != null)
            {
                if (hasBounds)
                {
                    bounds.Encapsulate(childRenderer.bounds);
                }
                else
                {
                    bounds = childRenderer.bounds;
                    hasBounds = true;
                }
            }
            else
            {
                bounds = GetBounds(child.gameObject, bounds, hasBounds);
            }
        }

        return bounds;
    }
}