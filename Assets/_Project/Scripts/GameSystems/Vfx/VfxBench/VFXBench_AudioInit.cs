using System.Collections;
using System.Collections.Generic;
using BitCraft.Audio;
using UnityEngine;

namespace BitCraft.VFX
{
    public class VFXBench_AudioInit : MonoBehaviour
    {
        void Start()
        {
            EventAudio.InitPreConnect();
            EventAudio.InitPostConnect();
        }
    }
}