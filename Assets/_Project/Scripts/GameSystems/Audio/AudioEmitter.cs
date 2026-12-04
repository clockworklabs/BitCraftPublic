using FMODUnity;
using Sirenix.OdinInspector;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft.Audio
{
    [OnInspectorDispose("OnInspectorDispose")]
    [OnInspectorInit("OnInspectorInit")]
    public class AudioEmitter : MonoBehaviour
    {
        [InlineProperty, HideLabel]
        public AudioReference audioRef;

        [HideInEditorMode, ShowInInspector, InlineEditor]
        private AudioInstance audioInstance;

        private static bool previewAudioBanksLoaded = false;

        private void Start()
        {
            if (!Audio.GameStarted)
            {
                StartCoroutine(StartWhenGameStarted());
            }
            else
            {
                StartImmediately();
            }
        }

        private void StartImmediately()
        {
            audioInstance = Audio.CreateInstance(audioRef, transform);
            audioInstance.Play();
        }

        private void OnEnable()
        {
            if (audioInstance)
                audioInstance.Pause(false);
        }

        private void OnDisable()
        {
            if (audioInstance)
                audioInstance.Pause(true);
        }

        private void OnDestroy()
        {
            if (audioInstance)
                audioInstance.StopAndRelease();
        }

        private IEnumerator StartWhenGameStarted()
        {
            yield return new WaitUntil(() => Audio.GameStarted);
            StartImmediately();
        }

#if UNITY_EDITOR
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private void OnInspectorInit()
        {
            if(!previewAudioBanksLoaded)
            {
                EditorUtils.LoadPreviewBanks();
                previewAudioBanksLoaded = true;
            }
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private void OnInspectorDispose()
        {
            if(previewAudioBanksLoaded)
            {
                EditorUtils.UnloadPreviewBanks();
                previewAudioBanksLoaded = false;
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (audioRef.Event.IsNull)
                return;

            if (EditorUtils.System.getEvent(audioRef.Event.Path, out var eventDescr) != FMOD.RESULT.OK)
                return;

            if (eventDescr.getMinMaxDistance(out var min, out var max) != FMOD.RESULT.OK)
                return;

            Gizmos.color = new Color(1, 0.5f, 0.5f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, min);

            Gizmos.color = new Color(0.5f, 1, 0.5f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, max);
        }
#endif
    }
}