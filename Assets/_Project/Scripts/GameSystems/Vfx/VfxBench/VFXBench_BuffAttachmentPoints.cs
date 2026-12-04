using System;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft.VFX
{
    public class VFXBench_BuffAttachmentPoints : MonoBehaviour, IBuffAttachmentPoints
    {
        public Transform originTransform;

        public Transform overheadTransform;

        public Transform headTransform;

        public Transform chestTransform;

        public Transform mainHandTransform;

        public Transform offHandTransform;

        public Transform[] footTransforms;

        public Transform[] GetAttachmentPoints(VfxAttachmentPoint attachmentPoint)
        {
            return attachmentPoint switch
            {
                VfxAttachmentPoint.Origin => new[] { originTransform },
                VfxAttachmentPoint.Overhead => new[] { overheadTransform },
                VfxAttachmentPoint.Head => new[] { headTransform },
                VfxAttachmentPoint.Chest => new[] { chestTransform },
                VfxAttachmentPoint.MainHand => new[] { mainHandTransform },
                VfxAttachmentPoint.OffHand => new[] { offHandTransform },
                VfxAttachmentPoint.BothHands => new[] { mainHandTransform, offHandTransform },
                VfxAttachmentPoint.Feet => footTransforms,
                _ => throw new ArgumentOutOfRangeException(nameof(attachmentPoint), attachmentPoint, null)
            };
        }

        public void CopyEnemy(EnemyEntity e)
        {
            e.RefreshAttachmentPoints();

            IBuffAttachmentPoints a = e;
            originTransform = a.GetAttachmentPoints(VfxAttachmentPoint.Origin)[0];
            overheadTransform = a.GetAttachmentPoints(VfxAttachmentPoint.Overhead)[0];
            headTransform = a.GetAttachmentPoints(VfxAttachmentPoint.Head)[0];
            chestTransform = a.GetAttachmentPoints(VfxAttachmentPoint.Chest)[0];
            mainHandTransform = a.GetAttachmentPoints(VfxAttachmentPoint.MainHand)[0];
            offHandTransform = a.GetAttachmentPoints(VfxAttachmentPoint.OffHand)[0];
            footTransforms = a.GetAttachmentPoints(VfxAttachmentPoint.Feet);
        }

        public void CopyPlayer(CharacterTransforms t)
        {
            originTransform = t.transform;
            overheadTransform = t.OverheadTransform;
            headTransform = t.Head;
            chestTransform = t.Chest;
            mainHandTransform = t.MainHand;
            offHandTransform = t.OffHand;
            footTransforms = t.FootTransforms;
        }
    }
}