using Sirenix.OdinInspector;
using System;
using System.Collections;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using FMODUnity;

#if UNITY_EDITOR
using UnityEditor;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities.Editor;
#endif

namespace BitCraft.Audio
{
    [Serializable]
    public class AnimationEventAudio
    {
        [ListDrawerSettings(HideAddButton = true, HideRemoveButton = true, ShowFoldout = false, ListElementLabelName = "@this.ClipName", ElementColor = "DetermineColor")]
        [OnInspectorInit("RegisterForModelImport"), OnInspectorDispose("DeRegisterForModelImport")]
        [Searchable(FilterOptions = SearchFilterOptions.ISearchFilterableInterface)]
        public List<AnimClipAudioSet> ClipAudioSets = new();

        [SerializeField]
        [ShowIf("@this.entity == null")]
        private AnimationSFX entity;

        private bool refreshArmed = false;

        public AnimationEventAudio(AnimationSFX entity)
        {
            this.entity = entity;
        }

        public bool TryGetAudioForEvent(AnimationEvent e, out AudioReference audio)
        {
            audio = default;
            var audioSet = GetClipAudioSet(e.animatorClipInfo.clip.name);
            if (audioSet == null)
            {
                return false;
            }

            if (audioSet.TryGetEvent(e.stringParameter, out var audioOut))
            {
                if (!audioOut.PlaysAudio)
                    return false;

                audio = audioOut.Audio;
                return true;
            }

            return false;
        }

        #region Editor
#if UNITY_EDITOR && ODIN_INSPECTOR
        [PropertyOrder(-1)]
        [HorizontalGroup("Buttons")]
        [Button(Icon = SdfIconType.ArrowRepeat, Stretch = false, ButtonHeight = 30, ButtonAlignment = 0)]
        public void Refresh()
        {
            if (!entity || !entity.Animator || !entity.Animator.runtimeAnimatorController || entity.Animator.runtimeAnimatorController.animationClips == null)
                return;

            var clips = entity.Animator.runtimeAnimatorController.animationClips;

            for (int i = 0; i < clips.Length; i++)
            {
                AnimClipAudioSet audioSet;
                var existingSet = GetClipAudioSet(clips[i].name);
                if (existingSet != null)
                {
                    audioSet = existingSet;
                }
                else
                {
                    audioSet = new AnimClipAudioSet() { ClipName = clips[i].name };
                    ClipAudioSets.Add(audioSet);
                }

                var animEvents = clips[i].events;
                audioSet.SetEvents(animEvents, clips[i].length);
            }

            foreach(var set in ClipAudioSets)
            {
                bool matchFound = clips.Any(clip => clip.name.Equals(set.ClipName, StringComparison.OrdinalIgnoreCase));
                set.IsOrphan = !matchFound;
            }

            AssetDatabase.SaveAssets();
        }

        [HorizontalGroup("Buttons")]
        [Button("", Icon = SdfIconType.Trash, Stretch = false, ButtonHeight = 30, ButtonAlignment = 1)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin button")]
        private void Clear()
        {
            if (!entity || !entity.Animator || !entity.Animator.runtimeAnimatorController || entity.Animator.runtimeAnimatorController.animationClips == null)
                return;

            var confirm = EditorUtility.DisplayDialog("Clear", "Are you sure you want to clear out event data for this entity?", "OK", "Cancel");
            if (!confirm)
                return;

            ClipAudioSets.Clear();

            Refresh();
        }

        [OnInspectorGUI]
        private void CheckRefresh()
        {
            if (refreshArmed && Event.current.type == EventType.Layout)
            {
                Refresh();
                refreshArmed = false;
            }
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private void RegisterForModelImport()
        {
            AnimationSFX.OnModelImported -= ModelImported;
            AnimationSFX.OnModelImported += ModelImported;
            refreshArmed = false;
        }

        private void ModelImported(GameObject obj)
        {
            refreshArmed = true;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private void DeRegisterForModelImport()
        {
            AnimationSFX.OnModelImported -= ModelImported;
            refreshArmed = false;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private Color DetermineColor(int index, Color defaultCol)
        {
            var set = ClipAudioSets[index];
            Color tint = new Color(0.8f, 1.0f, 0.8f);

            if (set.IsOrphan)
                tint = new Color(1.0f, 0.5f, 0.5f);
            else if (set.HasNoAnimEvents())
                tint = Color.white;
            else if (set.HasOrphan())
                tint = new Color(1.0f, 1.0f, 0.5f);

            return tint * defaultCol;
        }
#endif
        #endregion

        private AnimClipAudioSet GetClipAudioSet(string clipName)
        {
            for (int i = 0; i < ClipAudioSets.Count; i++)
            {
                if (ClipAudioSets[i].ClipName == null)
                {
                    Debug.LogError($"Clip name of audio set {i} is null. This shouldn't ever happen!");
                    continue;
                }

                if (ClipAudioSets[i].ClipName.Equals(clipName, StringComparison.OrdinalIgnoreCase))
                    return ClipAudioSets[i];
            }
            return null;
        }
    }
}