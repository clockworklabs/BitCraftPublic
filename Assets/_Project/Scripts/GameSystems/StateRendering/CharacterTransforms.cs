using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft
{
    public class CharacterTransforms : MonoBehaviour
    {
        [field: SerializeField]
        public Transform MainHand { get; private set; }

        [field: SerializeField]
        public Transform OffHand { get; private set; }

        [field: SerializeField]
        public Transform Chest { get; private set; }

        [field: SerializeField]
        public Transform Head { get; private set; }

        [field: SerializeField]
        public Transform TargetTransform { get; private set; }

        [field: SerializeField]
        public Transform RangedAttackOrigin { get; private set; }

        [field: SerializeField]
        public Transform OverheadTransform { get; private set; }

        [field: SerializeField]
        public Transform[] FootTransforms { get; private set; }

        private Transform[] AllTransforms { get; set; }
        private HashSet<int> AllIds { get; } = new();
        private Dictionary<int, Vector3> AllPositions { get; } = new();
        private Dictionary<int, List<Action<Vector3>>> AllCallbacks { get; } = new();
        private Dictionary<VfxAttachmentPoint, Transform[]> _attachmentPoints;

        private void Awake()
        {
            AllTransforms = new[] { MainHand, OffHand, Chest, Head, TargetTransform, RangedAttackOrigin };
            foreach (var t in AllTransforms)
            {
                AllIds.Add(t.GetInstanceID());
            }

            _attachmentPoints = new Dictionary<VfxAttachmentPoint, Transform[]>
            {
                { VfxAttachmentPoint.Origin, new[] { transform } },
                { VfxAttachmentPoint.Overhead, new[] { OverheadTransform } },
                { VfxAttachmentPoint.Head, new []{Head} },
                { VfxAttachmentPoint.Chest, new []{Chest} },
                { VfxAttachmentPoint.MainHand, new []{MainHand} },
                { VfxAttachmentPoint.OffHand, new []{OffHand} },
                { VfxAttachmentPoint.BothHands, new []{MainHand, OffHand} },
                { VfxAttachmentPoint.Feet, FootTransforms }
            };
        }

        private void LateUpdate()
        {
            foreach (var t in AllTransforms)
            {
                var id = t.GetInstanceID();
                var newPosition = t.position;

                var fireEvent = !AllPositions.TryGetValue(id, out var prevPosition) || newPosition != prevPosition;

                AllPositions[id] = newPosition;

                if (fireEvent && AllCallbacks.TryGetValue(id, out var callbacks))
                {
                    foreach (var callback in callbacks)
                    {
                        callback?.Invoke(newPosition);
                    }
                }
            }
        }

        public Transform[] GetAttachmentPoints(VfxAttachmentPoint attachmentPoint)
        {
            if (_attachmentPoints != null && _attachmentPoints.TryGetValue(attachmentPoint, out var result))
            {
                return result;
            }

            Debug.LogError($"Player model couldn't find buff attachment points for {attachmentPoint}.");
            return new[] { transform };
        }

        public void RegisterPositionCallback(Transform transform, Action<Vector3> callback)
        {
            var id = transform.GetInstanceID();

            if (!AllIds.Contains(id))
            {
                throw new ArgumentException("The provided transform isn't a Character Transform");
            }

            if (!AllCallbacks.TryGetValue(id, out var callbacks))
            {
                callbacks = new List<Action<Vector3>>();
                AllCallbacks[id] = callbacks;
            }

            callbacks.Add(callback);
        }

        public void UnregisterPositionCallback(Transform transform, Action<Vector3> callback)
        {
            var id = transform.GetInstanceID();
            if (!AllCallbacks.TryGetValue(id, out var callbacks)) return;

            callbacks.Remove(callback);
        }
    }
}
