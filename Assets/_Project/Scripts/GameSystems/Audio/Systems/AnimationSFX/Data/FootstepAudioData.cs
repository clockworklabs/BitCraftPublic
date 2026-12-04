using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FMODUnity;

namespace BitCraft.Audio
{
    [Serializable]
    public class FootstepAudioData
    {
        [SerializeField]
        [ShowIf("@this.entitySFX == null")]
        private AnimationSFX entitySFX;

        public bool FootstepsEnabled = false;

        [SerializeField]
        [ShowIf("FootstepsEnabled")]
        [Indent(2)]
        public AudioReference FootstepAudio;

        public FootstepAudioData(AnimationSFX entitySFX)
        {
            this.entitySFX = entitySFX;
        }

#if UNITY_EDITOR
        [InfoBox("No foot transforms are listed on this entity. You have to set foot transforms up for footsteps to work correctly.", infoMessageType: InfoMessageType.Warning, visibleIfMemberName: "ShouldShowNoFeetWarning")]
        [ShowIf("ShouldShowNoFeetWarning")]
        [Button("Open Prefab", Icon = SdfIconType.Folder)]
        [Indent(2)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin Button")]
        private void OpenPrefab()
        {
            if (!entitySFX)
                return;

            entitySFX.OpenPrefab();
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private bool ShouldShowNoFeetWarning()
        {
            if (!FootstepsEnabled)
                return false;

            if (!entitySFX)
                return false;

            if (!entitySFX.Entity)
                return false;

            var audioComponent = entitySFX.Entity.GetComponentInChildren<AnimationAudio>();
            if (!audioComponent)
                return false;

            if (audioComponent.FootstepAudio == null || audioComponent.FootstepAudio.FootTransforms == null || audioComponent.FootstepAudio.FootTransforms.Count == 0)
                return true;

            return false;
        }
#endif
    }

}