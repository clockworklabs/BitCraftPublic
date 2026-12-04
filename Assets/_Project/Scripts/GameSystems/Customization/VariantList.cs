using UnityEngine;

[CreateAssetMenu(menuName = "Customization/VariantList")]
public class VariantList: ScriptableObject
{
    public Material[] variants;

    public Material GetMaterial(int index)
    {
        if (index < variants.Length)
        {
            return variants[index];
        }
        return null;
    }

}
