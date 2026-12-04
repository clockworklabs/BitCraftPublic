using UnityEngine;
using BitCraft.Spacetime;


[CreateAssetMenu(menuName = "Customization/HairPart")]
public class HairPart : AttachmentPart
{
    public Mesh fullMesh;
    public Mesh bottomMesh;
    public Mesh frontMesh;

    public void SetMesh(SkinnedMeshRenderer r, ClothingMask style, int index)
    {
        switch (style)
        {
            case ClothingMask.HairBottom:
                r.sharedMesh = bottomMesh;
                break;
            case ClothingMask.HairFront:
                r.sharedMesh = frontMesh;
                break;
            case ClothingMask.HairFull:
                r.sharedMesh = fullMesh;
                break;
            case ClothingMask.Bald:
                r.sharedMesh = null;
                return;
            default:
                r.sharedMesh = mesh;
                return;
        }
        SetVariant(r, index);
    }

    public override void SetMesh(SkinnedMeshRenderer r, int index)
    {
        Debug.LogError("Hair Parts require a hair style to display. Please use SetMesh(SkinnedMeshRenderer, HairStyle).");
    }
}