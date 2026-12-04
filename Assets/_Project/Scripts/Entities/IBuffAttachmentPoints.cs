using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft
{
    public interface IBuffAttachmentPoints
    {
        public Transform[] GetAttachmentPoints(VfxAttachmentPoint attachmentPoint);
    }
}