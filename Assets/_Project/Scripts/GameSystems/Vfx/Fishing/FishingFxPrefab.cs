using System;
using UnityEngine;

namespace BitCraft.VFX.Fishing
{
    public class FishingFxPrefab : MonoBehaviour
    {
        [SerializeField]
        private LineRenderer line;

        [SerializeField]
        private GameObject ripples;

        [SerializeField]
        private Transform bobberRoot;

        [SerializeField]
        private Transform bobberLineAnchor;

        private Transform _rodAnchor;

        public void EnableFx(Transform rodAnchor, Vector3 target)
        {
            _rodAnchor = rodAnchor;
            line.enabled = true;
            UpdateLine();

            target.y += 0.05f;
            ripples.transform.position = target;
            ripples.SetActive(true);

            target.y -= 0.2f;
            bobberRoot.transform.position = target;
        }

        public void DisableFx()
        {
            line.enabled = false;
            ripples.SetActive(false);
        }

        private void LateUpdate()
        {
            if (line.enabled)
            {
                UpdateLine();
            }
        }

        private void UpdateLine()
        {
            line.SetPosition(0, _rodAnchor.position);
            line.SetPosition(1, bobberLineAnchor.position);
        }
    }
}