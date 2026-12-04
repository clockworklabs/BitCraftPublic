using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using UnityEngine;

namespace BitCraft.VFX
{
    public class EntityBuffVfx
    {
        public class BuffVfx
        {
            public int BuffId;
            public VfxInstance[] VfxInstances;
            public Coroutine TimeoutCoroutine;
            public int StartTimestamp;
        }

        public ulong EntityId;
        public GameObject GameObject;
        public IBuffAttachmentPoints AttachmentPoints;
        public List<BuffVfx> ActiveVfx;

        public EntityBuffVfx(ulong entityId, GameObject gameObject)
        {
            EntityId = entityId;
            GameObject = gameObject;
            ActiveVfx = new List<BuffVfx>();
            AttachmentPoints = gameObject.GetComponentInChildren<IBuffAttachmentPoints>();
            if (AttachmentPoints == null)
            {
                Debug.LogError($"Couldn't find buff attachment points for entity at {gameObject.transform.GetFullScenePath()}. " +
                               $"All buff vfx will play at its origin.");
            }

            UpdateVfx();
        }

        public void UpdateVfx(ActiveBuffState buffsState = null)
        {
            if (buffsState == null && !ActiveBuffState.TryGet(EntityId, out buffsState))
            {
                return;
            }

            foreach (var buff in buffsState.ActiveBuffs)
            {
                if (!BuffDesc.TryGet(buff.BuffId, out var buffDesc))
                {
                    continue;
                }
                var hasVfx = !string.IsNullOrEmpty(buffDesc.Vfx);
                if (!hasVfx)
                {
                    continue;
                }

                var vfxIndex = GetVfxIndex(buff.BuffId);
                var isPlayingVfx = vfxIndex >= 0;
                var expired = ActiveBuffState.BuffRemainingTime(buff) == 0f;

                if (!expired && isPlayingVfx)
                {
                    UpdateBuffVfx(buff, vfxIndex);
                }

                if (expired && isPlayingVfx)
                {
                    RemoveVfxAtIndex(vfxIndex);
                }

                if (!expired && !isPlayingVfx)
                {
                    SpawnBuffVfx(buff, buffDesc.Vfx, buffDesc.VfxAttachmentPoint);
                }
            }

            for (var i = ActiveVfx.Count - 1; i >= 0; i--)
            {
                var isOrphan = buffsState.ActiveBuffs.All(b => b.BuffId != ActiveVfx[i].BuffId);
                if (isOrphan)
                {
                    RemoveVfxAtIndex(i);
                }
            }
        }

        public void ClearVfx()
        {
            for (var i = ActiveVfx.Count - 1; i >= 0; i--)
            {
                RemoveVfxAtIndex(i);
            }
        }

        private void UpdateBuffVfx(ActiveBuff buff, int vfxIndex)
        {
            var vfx = ActiveVfx[vfxIndex];
            if (vfx.StartTimestamp == buff.BuffStartTimestamp.Value)
            {
                return;
            }

            SharedGameObject.Instance.StopCoroutine(vfx.TimeoutCoroutine);
            vfx.StartTimestamp = buff.BuffStartTimestamp.Value;
            vfx.TimeoutCoroutine = SharedGameObject.Instance.StartCoroutine(Timeout(buff));
        }

        private void SpawnBuffVfx(ActiveBuff buff, string vfxKey, VfxAttachmentPoint attachmentPoint)
        {
            var attachmentPoints = AttachmentPoints != null
                ? AttachmentPoints.GetAttachmentPoints(attachmentPoint)
                : new[] { GameObject.transform };

            var instances = new VfxInstance[attachmentPoints.Length];
            for (var i = 0; i < attachmentPoints.Length; i++)
            {
                var t = attachmentPoints[i];
                if (t == null)
                {
                    t = GameObject.transform;
                    Debug.LogError($"Null attachment point transform for entity at {GameObject.transform.GetFullScenePath()} " +
                                   $"when trying to find attachment point {attachmentPoint}");
                }

                var vfx = Vfx.CreateInstance(vfxKey, GameObject);
                vfx.transform.position = t.position;
                vfx.Follow(t, true);
                vfx.Play();

                instances[i] = vfx;
            }

            var timeoutCoroutine = SharedGameObject.Instance.StartCoroutine(Timeout(buff));

            ActiveVfx.Add(new BuffVfx
            {
                BuffId = buff.BuffId,
                VfxInstances = instances,
                TimeoutCoroutine = timeoutCoroutine,
                StartTimestamp = buff.BuffStartTimestamp.Value
            });
        }

        private void RemoveVfxAtIndex(int index)
        {
            foreach (var vfx in ActiveVfx[index].VfxInstances)
            {
                vfx.StopAndRelease();
            }
            SharedGameObject.Instance.StopCoroutine(ActiveVfx[index].TimeoutCoroutine);
            ActiveVfx.RemoveAt(index);
        }

        private int GetVfxIndex(int buffId)
        {
            return ActiveVfx.FindIndex(v => v.BuffId == buffId);
        }

        private IEnumerator Timeout(ActiveBuff buff)
        {
            yield return new WaitForSeconds(ActiveBuffState.BuffRemainingTime(buff));

            var index = GetVfxIndex(buff.BuffId);
            if (index < 0)
            {
                yield break;
            }

            RemoveVfxAtIndex(index);
        }
    }
}