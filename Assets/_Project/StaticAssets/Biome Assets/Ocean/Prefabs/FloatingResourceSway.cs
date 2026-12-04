using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft
{
    public class FloatingResourceSway : MonoBehaviour
    {
        [Header("Bobbing Settings")]
        [SerializeField] private float bobHeight = 0.1f;
        [SerializeField] private float bobSpeed = 1f;

        [Header("Sway Settings")]
        [SerializeField] private float swayAmount = 5f;
        [SerializeField] private float swaySpeed = 0.5f;

        [Header("Offset Settings")]
        [SerializeField] private float offsetScale = 0.5f; // Higher = more desync between objects

        private Vector3 startPos;
        private Quaternion startRot;

        private float phaseOffset;

        void Start()
        {
            startPos = transform.localPosition;
            startRot = transform.localRotation;

            // Generate an offset based on world position
            // Uses a simple noise-like hash of x and z (so nearby positions give nearby offsets)
            phaseOffset = (Mathf.Sin(transform.position.x * 0.5f) +
                           Mathf.Cos(transform.position.z * 0.5f)) * offsetScale;
        }

        void Update()
        {
            float t = Time.time;

            // Bobbing motion with offset
            float newY = startPos.y + Mathf.Sin((t * bobSpeed) + phaseOffset) * bobHeight;

            // Swaying motion with offset
            float swayZ = Mathf.Sin((t * swaySpeed) + phaseOffset) * swayAmount;

            // Apply position and rotation
            transform.localPosition = new Vector3(startPos.x, newY, startPos.z);
            transform.localRotation = startRot * Quaternion.Euler(0f, 0f, swayZ);
        }
    }
}