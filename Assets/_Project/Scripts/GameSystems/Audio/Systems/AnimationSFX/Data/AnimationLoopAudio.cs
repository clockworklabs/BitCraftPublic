using FMODUnity;
using Sirenix.OdinInspector;
using System;
using System.Collections;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

#if UNITY_EDITOR
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.Audio
{
    [Serializable]
    public class AnimationLoopAudio
    {
        public AudioReference LoopWhileAlive;

        [ListDrawerSettings(ShowFoldout = false, ListElementLabelName = "ClipName", ElementColor = "GetColor")]
        [ValueDropdown("GetLoopClips", DrawDropdownForListElements = false, ExcludeExistingValuesInList = true)]
        public List<AnimationLoopAudioEntry> LoopingClips = new();

        [SerializeField]
        [ShowIf("@this.entity == null")]
        private AnimationSFX entity;

        public AnimationLoopAudio(AnimationSFX entity)
        {
            this.entity = entity;
        }

        public AudioReference? GetLoopingAudioForClip(AnimationClip clip)
        {
            for (int i = 0; i < LoopingClips.Count; i++)
            {
                if (LoopingClips[i].ClipName.Equals(clip.name, StringComparison.InvariantCultureIgnoreCase))
                    return LoopingClips[i].AudioLoop;
            }
            return null;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin callback")]
        private IEnumerable GetLoopClips()
        {
            if (!entity.Animator)
                return null;

            var clips = entity.Animator.runtimeAnimatorController.animationClips;
            if (clips == null)
                return null;

            return clips.Select(clip => new AnimationLoopAudioEntry { ClipName = clip.name })
                        .Select(entry => new ValueDropdownItem(entry.ClipName, entry));
        }

        [PropertyOrder(-1)]
        [HorizontalGroup("Buttons")]
        [Button(Icon = SdfIconType.ArrowRepeat, Stretch = false, ButtonHeight = 30, ButtonAlignment = 0)]
        public void Refresh()
        {
            var existingClips = entity.Animator.runtimeAnimatorController.animationClips;

            for (int i = 0; i < LoopingClips.Count; i++)
            {
                var entry = LoopingClips[i];

                entry.IsOrphan = !existingClips.Any(clip => clip.name.Equals(entry.ClipName, StringComparison.OrdinalIgnoreCase));

                LoopingClips[i] = entry;
            }
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin callback")]
        private Color GetColor(int index, Color defaultCol)
        {
            Color tint = new Color(0.8f, 1.0f, 0.8f);
            var entry = LoopingClips[index];
            if (entry.IsOrphan || entry.AudioLoop.IsNull)
                tint = new Color(1.0f, 0.8f, 0.8f);

            return defaultCol * tint;
        }
    }

    [Serializable]
    public struct AnimationLoopAudioEntry
    {
        [ShowIf("IsOrphan"), LabelText("Rename"), Delayed, OnValueChanged("EntryRenamed"), VerticalGroup("Rename")]
        public string ClipName;

        [InlineProperty, HideLabel]
        public AudioReference AudioLoop;

        [HideInInspector]
        public bool IsOrphan;

        #region Editor stuff
#if UNITY_EDITOR && ODIN_INSPECTOR
        [DisplayAsString(false), HideLabel, ShowIf("IsOrphan"), ShowInInspector, VerticalGroup("Rename")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin label")]
        private string orphanWarning 
        {
            get { return $"No clip named '{ClipName}' was found on this prefab's animator. This usually happens if a clip " +
                         $"got removed from the animator, or renamed. Either rename this to match a clip on the animator, or delete this.";}
            set { }
        }

        [DisplayAsString(false), HideLabel, ShowIf("@this.AudioLoop.IsNull"), ShowInInspector]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin label")]
        private string noAudioWarning => "No audio has been assigned to this. Either delete this entry, or give it some audio.";

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin callback")]
        private void EntryRenamed(InspectorProperty prop)
        {
            var parentProp = prop.FindParent(p => p.ValueEntry?.WeakSmartValue is AnimationLoopAudio, false);
            var parent = (AnimationLoopAudio)parentProp.ValueEntry.WeakSmartValue;
            parent.Refresh();
        }
#endif
        #endregion
    }
}