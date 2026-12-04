using BitCraft.Audio;
using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using FMODUnity;

#if UNITY_EDITOR
using BitCraft.StaticData;
using UnityEditor;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities.Editor;
#endif

namespace BitCraft.Audio
{
    [Serializable]
    public class AnimClipAudioSet : ISearchFilterable
    {
        [Serializable]
        public class AudioEvent
        {
            [HorizontalGroup("Audio", width: 20)]
            [HideLabel]
            public bool PlaysAudio = false;

            [ReadOnly]
            [HorizontalGroup("Audio", width: 150)]
            [HideLabel]
            public string Key;

            [ShowIf("PlaysAudio")]
            [HorizontalGroup("Audio")]
            [HideLabel]
            [LabelWidth(20)]
            public AudioReference Audio;

            [HideInInspector]
            public bool IsOrphan;

            [HideInInspector]
            public float EventTime;

#if UNITY_EDITOR && ODIN_INSPECTOR
            [InfoBox("Orphaned event!", InfoMessageType.Warning)]
            [HorizontalGroup("Orphan", VisibleIf = "IsOrphan")]
            [DisplayAsString(false), ShowInInspector, HideLabel]
            [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
            private string warningMessage
            {
                get { return $"  No occurence of the '{Key}' event was found in this animation clip."; }
                set { }
            }

            [Button("Add Event", Icon = SdfIconType.Plus, DisplayParameters = false)]
            [HorizontalGroup("Orphan", width: 100)]
            [VerticalGroup("Orphan/Actions")]
            [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
            private void Add(InspectorProperty prop, AnimationSFX root)
            {
                var setProp = prop.FindParent(parent => parent.ValueEntry?.WeakSmartValue?.GetType() == typeof(AnimClipAudioSet), false);
                var set = setProp.ValueEntry.WeakSmartValue as AnimClipAudioSet;
                var clip = set.FindClip(root);

                set.AddEventToClip(clip, new AnimationEvent() { functionName = "TriggerAudio", stringParameter = Key, time = EventTime });
            }

            [Button("Delete", Icon = SdfIconType.Trash, DisplayParameters = false)]
            [VerticalGroup("Orphan/Actions")]
            [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
            private void Delete(InspectorProperty prop)
            {
                var setProp = prop.FindParent(parent => parent.ValueEntry?.WeakSmartValue?.GetType() == typeof(AnimClipAudioSet), false);
                var set = setProp.ValueEntry.WeakSmartValue as AnimClipAudioSet;

                set.DeleteEvent(Key);
            }
#endif
        }

        [HideInInspector]
        public string ClipName;

        /// <summary>This clipset's ClipName doesn't match any clip in the Animator.</summary>
        [HideInInspector]
        public bool IsOrphan;

        [SerializeField]
        [ListDrawerSettings(ShowFoldout = false, IsReadOnly = true)]
        [HideIf("HasNoAnimEvents")]
        private List<AudioEvent> animEvents;

        [ShowIf("HasNoAnimEvents"), DisplayAsString, ShowInInspector, HideLabel]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private string noAnimEventsWarning = $"No animation events that call 'TriggerAudio' detected.";

        [InfoBox("Orphaned Clip!", InfoMessageType.Error)]
        [HorizontalGroup("Orphan", VisibleIf = "IsOrphan")]
        [DisplayAsString(false), ShowInInspector, HideLabel]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private string orphanMessage
        {
            get { return $"No animation clip named '{ClipName}' was found in the animator! This is likely due to a clip rename. You can rename the clip to match '{ClipName}', or copy data over to the new clip then delete this."; }
            set { }
        }

#if UNITY_EDITOR && ODIN_INSPECTOR
        [Button("Open", Icon = SdfIconType.Folder2Open, DisplayParameters = false)]
        [HorizontalGroup("Buttons", width: 80), PropertyOrder(-1)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin button")]
        private void SelectFBX(AnimationSFX root)
        {
            var clip = FindClip(root);

            string fbxPath = AssetDatabase.GetAssetOrScenePath(clip);
            var fbxAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(fbxPath);
            StaticDataHelper.OpenInspectorWindowNearCursor(fbxAsset);
        }

        [Button("Select", Icon = SdfIconType.Cursor, DisplayParameters = false)]
        [HorizontalGroup("Buttons", width: 80)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin button")]
        private void Select(AnimationSFX root)
        {
            var clip = FindClip(root);

            Selection.activeObject = clip;
            EditorGUIUtility.PingObject(clip);
        }

        [Button("Add New", Icon = SdfIconType.Plus, DisplayParameters = false)]
        [HorizontalGroup("Buttons", width: 80)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin button")]
        private void AddNew(AnimationSFX root)
        {
            var popupClass = new StringPopup();
            var window = OdinEditorWindow.InspectObjectInDropDown(popupClass);
            popupClass.Callback = (key) =>
            {
                window.Close();
                AddEventToClip(FindClip(root), new AnimationEvent() { functionName = "TriggerAudio", stringParameter = key });
            };
        }

        public AnimationClip FindClip(AnimationSFX root)
        {
            var matches = root.Animator.runtimeAnimatorController.animationClips
                .Where(clip => clip.name.Equals(ClipName, StringComparison.OrdinalIgnoreCase));

            if (matches.Count() <= 0)
                return null;

            return matches.FirstOrDefault();
        }

        public void AddEventToClip(AnimationClip runtimeClip, AnimationEvent newEvent)
        {
            var modelImporter = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(runtimeClip));

            var clipAnims = modelImporter.clipAnimations;

            int clipIndex = -1;
            for (int i = 0; i < clipAnims.Length; i++)
            {
                if (clipAnims[i].name.Equals(runtimeClip.name, StringComparison.OrdinalIgnoreCase))
                {
                    clipIndex = i;
                    break;
                }
            }

            if (clipIndex == -1)
            {
                Debug.Log($"Couldn't find clip {runtimeClip.name}. Going to re-try via defaultClipAnimations.");
                clipAnims = modelImporter.defaultClipAnimations;

                for (int i = 0; i < clipAnims.Length; i++)
                {
                    if (clipAnims[i].name.Equals(runtimeClip.name, StringComparison.OrdinalIgnoreCase))
                    {
                        clipIndex = i;
                        break;
                    }
                }
            }

            if (clipIndex == -1)
            {
                Debug.LogError($"Couldn't find clip {runtimeClip.name}.");
                return;
            }

            var assetClip = clipAnims[clipIndex];

            // There are some weird cases where the event goes out of bounds.
            if (newEvent.time < 0 || newEvent.time > runtimeClip.length)
            {
                newEvent.time = 0;
            }

            var clipEvents = new List<AnimationEvent>(assetClip.events) { newEvent };
            assetClip.events = clipEvents.ToArray();

            clipAnims[clipIndex] = assetClip;

            modelImporter.clipAnimations = clipAnims;

            modelImporter.SaveAndReimport();
        }

        public bool HasNoAnimEvents()
        {
            return animEvents == null || animEvents.Count <= 0;
        }

        public bool HasOrphan()
        {
            return animEvents.Where(ev => ev.IsOrphan).Any();
        }

        [Button("Delete", Icon = SdfIconType.Trash, DisplayParameters = false)]
        [HorizontalGroup("Orphan", width: 90)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin Button")]
        private void DeleteThisOrphanEntry(AnimationSFX root)
        {
            root.eventClips.ClipAudioSets.Remove(this);
            root.eventClips.Refresh();
        }
#endif

        public bool IsMatch(string searchString)
        {
            if (ClipName == null) return false;
            return ClipName.Contains(searchString, StringComparison.OrdinalIgnoreCase);
        }

        public void SetEvents(AnimationEvent[] fbxEvents, float clipLength)
        {
            if (animEvents == null)
                animEvents = new();

            // Add new events
            if (fbxEvents != null)
            {
                for (int i = 0; i < fbxEvents.Length; i++)
                {
                    var e = fbxEvents[i];
                    if (!e.functionName.Equals("TriggerAudio"))
                        continue;
                    TryAddEvent(e.stringParameter);
                }
            }

            // Mark orphan events
            foreach (AudioEvent e in animEvents)
            {
                bool hasMatch = fbxEvents.Any(x => x.stringParameter == e.Key);
                e.IsOrphan = !hasMatch;
            }

            // Update valid events with extra info
            foreach (AudioEvent ev in animEvents)
            {
                if (ev.IsOrphan)
                    continue;

                var eventOnFBX = fbxEvents.Where(e => e.stringParameter == ev.Key).First();
                ev.EventTime = eventOnFBX.time / clipLength; // The FBX meta actually stores event timings as percentages. 
            }
        }

        public bool TryGetEvent(string key, out AudioEvent ev)
        {
            for (int i = 0; i < animEvents.Count; i++)
            {
                if (animEvents[i].Key == key)
                {
                    ev = animEvents[i];
                    return true;
                }
            }

            ev = default;
            return false;
        }

        public bool HasEventWithKey(string key)
        {
            return TryGetEvent(key, out _);
        }

        public void DeleteEvent(string key)
        {
            for (int i = animEvents.Count - 1; i >= 0; i--)
                if (animEvents[i].Key == key)
                    animEvents.RemoveAt(i);
        }

        private void TryAddEvent(string key)
        {
            if (!HasEventWithKey(key))
                animEvents.Add(new AudioEvent { Key = key });
        }

        [Serializable]
        private class StringPopup
        {
            public string EventKey;
            public Action<string> Callback;

            [Button]
            public void Add()
            {
                Callback?.Invoke(EventKey);
            }
        }
    }
}