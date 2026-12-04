using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace BitCraft._Project.StaticAssets.InProgress.Tree_package
{
    public class FadeDitherOpaqueLOD : MonoBehaviour
    {
        public List<Renderer> LOD0 = new();

        public GameObject CombinedGroupObject;

        private int _lodLevel;
        private int _activePartCount;
        private bool _locked;

        private void Awake()
        {
            _activePartCount = 0;
            _locked = false;
            _lodLevel = 1;
        }

        public void SetFadeDitherRenderersRenderers(List<Renderer> renderers)
        {
            LOD0 = renderers;
            foreach (var rend in renderers)
            {
                rend.enabled = _lodLevel == 0;
            }
        }

        public void ActivatePart()
        {
            if (_lodLevel == 1)
            {
                SetLOD(0);
            }

            _activePartCount++;
            _activePartCount = math.clamp(_activePartCount, 0, LOD0.Count);
        }

        public void DeactivatePart()
        {
            _activePartCount--;
            if (_activePartCount <= 0)
            {
                SetLOD(1);
            }

            _activePartCount = math.clamp(_activePartCount, 0, LOD0.Count);
        }

        public void SetLOD(int lod)
        {
            if (_locked)
            {
                return;
            }

            _lodLevel = lod;

            var active = _lodLevel == 0;
            foreach (var rend in LOD0)
            {
                rend.enabled = active;
            }

            CombinedGroupObject.SetActive(!active);
        }

        public void LockLOD(int i)
        {
            SetLOD(i);
            _locked = true;
        }

        public void SetCombinedGroupObject(GameObject combinedGroupObj)
        {
            CombinedGroupObject = combinedGroupObj;
        }
    }
}