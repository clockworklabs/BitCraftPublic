using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Audio;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BitCraft.VFX
{
    public class AnimationEventVfx : ScriptableObject
    {
        [SerializeField, HideLabel, PreviewField(alignment: ObjectFieldAlignment.Left, height: 45), PropertyOrder(-2),
         HorizontalGroup("Title", width: 50)]
        private GameObject entity;

        [PureLabel, HorizontalGroup("Title")]
        private string nameLabel
        {
            get { return entity != null ? entity.name : "?"; }
            set { }
        }

        [ListDrawerSettings(HideAddButton = true, HideRemoveButton = true, ShowFoldout = false,
            ListElementLabelName = "@this.ClipName", ElementColor = "DetermineColor")]
        [OnInspectorInit("RegisterForModelImport"), OnInspectorDispose("DeRegisterForModelImport")]
        [Searchable(FilterOptions = SearchFilterOptions.ISearchFilterableInterface)]
        public List<AnimationEventVfx_ClipEvents> Clips = new();

        public Animator Animator => entity.GetComponentInChildren<Animator>();

        private bool refreshArmed = false;

        public void Setup(GameObject entity)
        {
            this.entity = entity;
        }

        // public bool TryGetAudioForEvent(AnimationEvent e, out AudioReference audio)
        // {
        //     audio = default;
        //     var audioSet = GetClipAudioSet(e.animatorClipInfo.clip.name);
        //     if (audioSet == null)
        //     {
        //         return false;
        //     }
        //
        //     if (audioSet.TryGetEvent(e.stringParameter, out var audioOut))
        //     {
        //         if (!audioOut.PlaysAudio)
        //             return false;
        //
        //         audio = audioOut.Audio;
        //         return true;
        //     }
        //
        //     return false;
        // }

        #region Editor

#if UNITY_EDITOR && ODIN_INSPECTOR
        [PropertyOrder(-1)]
        [HorizontalGroup("Buttons")]
        [Button(Icon = SdfIconType.ArrowRepeat, Stretch = false, ButtonHeight = 30, ButtonAlignment = 0)]
        public void Refresh()
        {
            if (!entity || !Animator || !Animator.runtimeAnimatorController ||
                Animator.runtimeAnimatorController.animationClips == null)
                return;

            var clips = Animator.runtimeAnimatorController.animationClips;

            for (int i = 0; i < clips.Length; i++)
            {
                AnimationEventVfx_ClipEvents clipEvents;
                var existingSet = GetClipEvents(clips[i].name);
                if (existingSet != null)
                {
                    clipEvents = existingSet;
                }
                else
                {
                    clipEvents = new AnimationEventVfx_ClipEvents() { ClipName = clips[i].name };
                    Clips.Add(clipEvents);
                }

                var animEvents = clips[i].events;
                clipEvents.SetEvents(animEvents, clips[i].length);
            }

            foreach (var set in Clips)
            {
                bool matchFound = clips.Any(clip => clip.name.Equals(set.ClipName, StringComparison.OrdinalIgnoreCase));
                set.IsOrphan = !matchFound;
            }

            AssetDatabase.SaveAssets();
        }

        [HorizontalGroup("Buttons")]
        [Button("", Icon = SdfIconType.Trash, Stretch = false, ButtonHeight = 30, ButtonAlignment = 1)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members",
            Justification = "Odin button")]
        private void Clear()
        {
            if (!entity || !Animator || !Animator.runtimeAnimatorController ||
                Animator.runtimeAnimatorController.animationClips == null)
                return;

            var confirm = EditorUtility.DisplayDialog("Clear",
                "Are you sure you want to clear out event data for this entity?", "OK", "Cancel");
            if (!confirm)
                return;

            Clips.Clear();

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

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members",
            Justification = "Odin")]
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

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members",
            Justification = "Odin")]
        private void DeRegisterForModelImport()
        {
            AnimationSFX.OnModelImported -= ModelImported;
            refreshArmed = false;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members",
            Justification = "Odin")]
        private Color DetermineColor(int index, Color defaultCol)
        {
            var set = Clips[index];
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

        private AnimationEventVfx_ClipEvents GetClipEvents(string clipName)
        {
            for (int i = 0; i < Clips.Count; i++)
            {
                if (Clips[i].ClipName == null)
                {
                    Debug.LogError($"Clip name of clip events {i} is null. This shouldn't ever happen!");
                    continue;
                }

                if (Clips[i].ClipName.Equals(clipName, StringComparison.OrdinalIgnoreCase))
                    return Clips[i];
            }

            return null;
        }
    }
}