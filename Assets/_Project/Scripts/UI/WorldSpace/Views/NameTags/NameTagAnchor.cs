using System;
using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public class NameTagAnchor : MonoBehaviour
    {
        private SapStem<Vector3> OnMovedStem { get; } = new();
        public SapTargets<Vector3> OnMoved => OnMovedStem.Targets;

        private Vector3 _position;
        public Vector3 Position
        {
            get => _position;
            private set
            {
                if (RishUtils.MemCmp(value, _position) || (Mathf.Approximately(value.x, _position.x) && Mathf.Approximately(value.y, _position.y) && Mathf.Approximately(value.z, _position.z))) return;

                _position = value;

                OnMovedStem.Send(value);
            }
        }

        private void LateUpdate()
        {
            Position = transform.position;
        }
    }
}