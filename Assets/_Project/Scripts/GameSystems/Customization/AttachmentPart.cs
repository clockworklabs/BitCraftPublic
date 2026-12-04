using System;
using System.Globalization;
using UnityEngine;


// Used for any piece that can't show skin

[CreateAssetMenu(menuName = "Customization/AttachmentPart")]
public class AttachmentPart : ScriptableObject
{
    [Serializable]
    public class ClothingMaterialVariant
    {
        public Material[] clothingMaterials;
    }

    public Mesh mesh;
    public ClothingMaterialVariant[] materialVariants;

    public virtual void SetMesh(SkinnedMeshRenderer r, int index)
    {
        r.sharedMesh = mesh;
        SetVariant(r, index);
    }

    public virtual void SetMesh(MeshRenderer r, int index)
    {
        r.GetComponent<MeshFilter>().sharedMesh = mesh;
        SetVariant(r, index);
    }

    public virtual void SetVariant(SkinnedMeshRenderer r, int index)
    {
        r.materials = GetClothingMaterialsForIndex(index);
    }

    public virtual void SetVariant(MeshRenderer r, int index)
    {
        r.materials = GetClothingMaterialsForIndex(index);
    }

    public void OverrideMaterial(SkinnedMeshRenderer r, Material mat)
    {
        r.material = mat;
    }

    public virtual void SetVariantColor(SkinnedMeshRenderer r, Color? color, Vector4? emission)
    {
        if (color.HasValue)
        {
            r.material.color = color.Value;
        }
        if (emission.HasValue)
        {
            r.material.SetVector("Color_82c8396190e14e88be8b2ddb4f9e3b5e", emission.Value);
        }
    }

    public virtual void SetVariantColor(MeshRenderer r, Color? color, Vector4? emission)
    {
        if (color.HasValue)
        {
            r.material.color = color.Value;
        }
        if (emission.HasValue)
        {
            r.material.SetVector("Color_82c8396190e14e88be8b2ddb4f9e3b5e", emission.Value);
        }
    }

    public virtual void SetVariantColor(SkinnedMeshRenderer r, string color, string emission)
    {
        Vector4? emissionValue = null;
        Color? colorValue = null;

        if (!string.IsNullOrEmpty(emission))
        {
            if (StringToHDR(emission, out var ev))
            {
                emissionValue = ev;
            }
            else
            {
                Debug.LogError($"Bad color format for emission {emission}");
            }
        }
        if (!string.IsNullOrEmpty(color))
        {
            if (ColorUtility.TryParseHtmlString(color, out var cv))
            {
                colorValue = cv;
            }
            else
            {
                Debug.LogError($"Bad color format for color {color}");
            }
        }
        SetVariantColor(r, colorValue, emissionValue);
    }

    public virtual void SetVariantColor(MeshRenderer r, string color, string emission)
    {
        Vector4? emissionValue = null;
        Color? colorValue = null;

        if (!string.IsNullOrEmpty(emission))
        {
            if (StringToHDR(emission, out var ev))
            {
                emissionValue = ev;
            }
            else
            {
                Debug.LogError($"Bad color format for emission {emission}");
            }
        }
        if (!string.IsNullOrEmpty(color))
        {
            if (ColorUtility.TryParseHtmlString(color, out var cv))
            {
                colorValue = cv;
            }
            else
            {
                Debug.LogError($"Bad color format for color {color}");
            }
        }
        SetVariantColor(r, colorValue, emissionValue);
    }

    public void SetMaterialVariant(int index, Material[] clothingMaterials)
    {
        EnsureMaterialVariantCapacity(index + 1);
        materialVariants[index] = new ClothingMaterialVariant
        {
            clothingMaterials = clothingMaterials ?? Array.Empty<Material>(),
        };
    }

    public Material[] GetClothingMaterialsForMigration(int index)
    {
        return GetClothingMaterialsForIndex(index, logMissingVariant: false);
    }

    protected Material[] GetClothingMaterialsForIndex(int index, bool logMissingVariant = true)
    {
        if (materialVariants == null || index < 0 || index >= materialVariants.Length)
        {
            if (logMissingVariant)
            {
                var configuredCount = materialVariants?.Length ?? 0;
                Debug.LogError($"{name}: Requested material variant {index}, but only {configuredCount} variants are configured.");
            }
            return Array.Empty<Material>();
        }

        return materialVariants[index]?.clothingMaterials ?? Array.Empty<Material>();
    }

    protected Material GetSingleMaterialForIndex(int index, bool logMissingVariant = true)
    {
        var clothingMaterials = GetClothingMaterialsForIndex(index, logMissingVariant);
        if (clothingMaterials.Length == 0)
        {
            return null;
        }

        return clothingMaterials[0];
    }

    protected void EnsureMaterialVariantCapacity(int size)
    {
        if (materialVariants == null)
        {
            materialVariants = new ClothingMaterialVariant[size];
            return;
        }

        if (materialVariants.Length < size)
        {
            Array.Resize(ref materialVariants, size);
        }
    }

    public static bool StringToHDR(string emission, out Vector4 v4)
    {
        v4 = new Vector4();
        try
        {
            var start = emission.IndexOf("(") + 1;
            var end = emission.IndexOf(")") - 1;
            var values = emission.Substring(start, end - start + 1).Replace(" ", "").Split(",");
            v4.x = float.Parse(values[0], CultureInfo.InvariantCulture);
            v4.y = float.Parse(values[1], CultureInfo.InvariantCulture);
            v4.z = float.Parse(values[2], CultureInfo.InvariantCulture);
            v4.w = float.Parse(values[3], CultureInfo.InvariantCulture);

            return true;
        }
        catch
        {
            return false;
        }
    }
}