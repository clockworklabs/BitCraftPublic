using RishUI;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public static class TransformExtensions
{
    /// <summary>
    /// Recursively searches from this transform amongst its children until a child of a particular name is found.
    /// </summary>
    public static Transform DeepFind(this Transform root, string name, bool substringMatch = false)
    {
        for (int n = 0; n < root.childCount; n++)
        {
            Transform child = root.GetChild(n);

            bool match;
            if (substringMatch)
                match = child.name.Contains(name, System.StringComparison.InvariantCultureIgnoreCase);
            else
                match = child.name.Equals(name, System.StringComparison.InvariantCultureIgnoreCase);

            if (match)
                return child;

            var result = child.DeepFind(name, substringMatch);
            if (result != null)
                return result;
        }
        return null;
    }

    /// <summary>
    /// Recursively searches from this transform amongst its children for a certain name. Appends each found transform to the given collection.
    /// </summary>
    public static void DeepFind(this Transform root, string name, ICollection<Transform> transforms, bool substringMatch = false)
    {
        for (int n = 0; n < root.childCount; n++)
        {
            Transform child = root.GetChild(n);

            bool match;
            if (substringMatch)
                match = child.name.Contains(name, System.StringComparison.InvariantCultureIgnoreCase);
            else
                match = child.name.Equals(name, System.StringComparison.InvariantCultureIgnoreCase);

            if (match)
                transforms.Add(child);

            child.DeepFind(name, transforms, substringMatch);
        }
    }

    public static string GetFullScenePath(this Transform t)
    {
        const int maxDepth = 50; // Just in case, we don't want another LightweightTransform incident...
        var hierarchy = new List<string> { t.name };

        var parent = t.parent;
        var depth = 0;
        while (parent != null && depth < maxDepth)
        {
            hierarchy.Add(parent.name);
            parent = parent.parent;
            depth++;
        }

        hierarchy.Reverse();
        return string.Join('/', hierarchy);
    }
}