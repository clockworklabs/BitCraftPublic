using BitCraft.Spacetime;
using FMODUnity;
using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft.Audio
{
    public class AudioBed : MonoBehaviour
    {
        [SerializeField]
        private AudioBedSettings settings;

        private AudioInstance[] instances;

        private void Start()
        {
            if (settings == null || settings.Events == null)
                return;

            instances = new AudioInstance[settings.Events.Length];
            for (int i = 0; i < settings.Events.Length; i++)
            {
                instances[i] = Audio.CreateInstance(settings.Events[i]);
                instances[i].Play();
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < instances.Length; i++)
            {
                instances[i].StopAndRelease();
            }
        }
    }
}