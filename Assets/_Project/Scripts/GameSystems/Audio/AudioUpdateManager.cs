using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Unity.Collections;

namespace BitCraft.Audio
{
    internal class AudioUpdateManager : MonoBehaviour
    {
        [SerializeField]
        private bool standaloneMode;

        public static bool IsStandaloneMode => Instance.standaloneMode;
        public static AudioUpdateManager Instance { get; private set; }
        public int InstanceCount => ActiveList.Count;

        private List<AudioInstance> ActiveList = new(256);

        private void Awake()
        {
            Instance = this;
            if (standaloneMode)
            {
                Audio.NotifyGameStarted();
            }
        }

        public void Register(AudioInstance i)
        {
            ActiveList.Add(i);
        }

        public void Unregister(AudioInstance i)
        {
            ActiveList.RemoveSwapBack(i);
        }

        private void Update()
        {
            if (!Audio.GameStarted && !standaloneMode)
            {
                return;
            }

            var globalParams = Params.GlobalParams.Instance;
            if (globalParams != null)
            {
                globalParams.UpdateManual();
            }

            // Mark did this <3
            for (var i = ActiveList.Count - 1; i >= 0; i--)
            {
                ActiveList[i].UpdateManual();
            }
        }

        public (FMOD.GUID guid, int count) GetMostCommonAudio()
        {
            var group = ActiveList.GroupBy(inst => inst.FmodEventInstanceGuid)
                .OrderByDescending(g => g.Count())
                .First(g => !g.Key.IsNull);

            return (group.Key, group.Count());
        }
    }
}