using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Unity.Collections;

namespace BitCraft.VFX
{
    internal class VfxUpdateManager : MonoBehaviour
    {
        public static VfxUpdateManager Instance { get; private set; }

        private void LateUpdate()
        {
            UpdateInstances();
            UpdateSourceBehaviours();
        }

        #region Update Instances
        private List<VfxInstance> UpdateActiveList = new(256);

        public void RegisterUpdateListener(VfxInstance i)
        {
            UpdateActiveList.Add(i);
        }

        public void UnregisterUpdateListener(VfxInstance i)
        {
            UpdateActiveList.RemoveSwapBack(i);
        }

        private void UpdateInstances()
        {
            for (int i = UpdateActiveList.Count - 1; i >= 0; i--)
            {
                var a = UpdateActiveList[i];
                a.UpdateManual();
            }
        }
        #endregion

        #region Update SourceBehaviours
        private List<VFXSourceBehaviour> UpdateListeners = new List<VFXSourceBehaviour>(256);

        public void RegisterUpdateListener(VFXSourceBehaviour i)
        {
            if (i is { ListenForUpdates: true })
            {
                UpdateListeners.Add(i);
            }
        }

        public void UnregisterUpdateListener(VFXSourceBehaviour i)
        {
            if (i is { ListenForUpdates: true })
            {
                UpdateListeners.RemoveSwapBack(i);
            }
        }

        private void UpdateSourceBehaviours()
        {
            for (int i = UpdateListeners.Count - 1; i >= 0; i--)
            {
                var a = UpdateListeners[i];
                a.Update();
            }
        }
        #endregion

        #region FixedUpdate SourceBehaviours
        private List<VFXSourceBehaviour> FixedUpdateListeners = new List<VFXSourceBehaviour>(256);

        private void Awake()
        {
            Instance = this;
        }

        public void RegisterFixedUpdateListener(VFXSourceBehaviour i)
        {
            if (i is { ListenForFixedUpdates: true })
            {
                FixedUpdateListeners.Add(i);
            }
        }

        public void UnregisterFixedUpdateListener(VFXSourceBehaviour i)
        {
            if (i is { ListenForFixedUpdates: true })
            {
                FixedUpdateListeners.RemoveSwapBack(i);
            }
        }

        private void FixedUpdate()
        {
            for (int i = FixedUpdateListeners.Count - 1; i >= 0; i--)
            {
                var a = FixedUpdateListeners[i];
                a.FixedUpdate();
            }
        }
        #endregion
    }
}