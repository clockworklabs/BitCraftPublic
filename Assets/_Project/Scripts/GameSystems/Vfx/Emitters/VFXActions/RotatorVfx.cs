using System;
using System.Collections;
using System.Collections.Generic;
using BitCraft.IconsTool;
using UnityEngine;
using UnityEngine.PlayerLoop;

namespace BitCraft
{
    public class RotatorVfx : MonoBehaviour
    {
        [Serializable]
        public struct Entry
        {
            public Transform transformToRotate;
            public Vector3 localAxisRotationSpeed;
        }

        [SerializeField]
        private List<Entry> rotators;
        public List<Entry> Rotators => rotators;

        private bool _hasReportedErrors;

        private void Update()
        {
            if (rotators == null)
            {
                Debug.LogError($"RotatorVFX on object {gameObject.GetGameObjectPath()} has a null rotators list. Disabling.");
                enabled = false;
                return;
            }

            foreach (var entry in rotators)
            {
                if (!_hasReportedErrors && entry.transformToRotate == null)
                {
                    Debug.LogError($"RotatorVFX on object {gameObject.GetGameObjectPath()} has a null transform to rotate.");
                    _hasReportedErrors = true;
                }

                if (entry.transformToRotate != null)
                {
                    entry.transformToRotate.Rotate(entry.localAxisRotationSpeed * Time.deltaTime);
                }
            }
        }
    }
}