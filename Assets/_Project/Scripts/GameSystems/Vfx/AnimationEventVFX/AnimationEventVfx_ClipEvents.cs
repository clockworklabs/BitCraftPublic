using BitCraft.Audio;
using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;

#if UNITY_EDITOR
using UnityEditor;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities.Editor;
#endif

namespace BitCraft.VFX
{
    [Serializable]
    public class AnimationEventVfx_ClipEvents : ISearchFilterable
    {
        [Serializable]
        public class AnimEvent
        {
            [ReadOnly, HideLabel]
            public string EventName;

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
                get { return $"  No occurence of the '{EventName}' event was found in this animation clip."; }
                set { }
            }

            [Button("Add Event", Icon = SdfIconType.Plus, DisplayParameters = false)]
            [HorizontalGroup("Orphan", width: 100)]
            [VerticalGroup("Orphan/Actions")]
            [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
            private void Add(InspectorProperty prop, AnimationEventVfx root)
            {
                var eventsProp = prop.FindParent(parent => parent.ValueEntry?.WeakSmartValue?.GetType() == typeof(AnimationEventVfx_ClipEvents), false);
                var ev = eventsProp.ValueEntry.WeakSmartValue as AnimationEventVfx_ClipEvents;
                var clip = ev.FindClip(root);

                ev.AddEventToClip(clip, new AnimationEvent() { functionName = "VFXEvent", stringParameter = EventName, time = EventTime });
            }

            [Button("Delete", Icon = SdfIconType.Trash, DisplayParameters = false)]
            [VerticalGroup("Orphan/Actions")]
            [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
            private void Delete(InspectorProperty prop)
            {
                var eventsProp = prop.FindParent(parent => parent.ValueEntry?.WeakSmartValue?.GetType() == typeof(AnimationEventVfx_ClipEvents), false);
                var ev = eventsProp.ValueEntry.WeakSmartValue as AnimationEventVfx_ClipEvents;

                ev.DeleteEvent(EventName);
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
        [HideIf("HasNoAnimEvents"), ListElementInlineButton("CopyToClipboard", "", SdfIconType.Clipboard)]
        private List<AnimEvent> animEvents;

        [ShowIf("HasNoAnimEvents"), DisplayAsString, ShowInInspector, HideLabel]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private string noAnimEventsWarning = $"No animation events that call 'VFXEvent' detected.";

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
        private void SelectFBX(AnimationEventVfx root)
        {
            var clip = FindClip(root);

            string fbxPath = AssetDatabase.GetAssetOrScenePath(clip);
            var fbxAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(fbxPath);
            GUIHelper.OpenInspectorWindow(fbxAsset);

            Type inspectorType = typeof(Editor).Assembly.GetType("UnityEditor.InspectorWindow");
            Vector2 mousePos = GUIUtility.GUIToScreenPoint(Event.current.mousePosition);
            Rect r = new Rect(mousePos.x, 0, 500, Screen.currentResolution.height - 50);

            EditorWindow.GetWindow(inspectorType).position = r;
        }

        [Button("Select", Icon = SdfIconType.Cursor, DisplayParameters = false)]
        [HorizontalGroup("Buttons", width: 80)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin button")]
        private void Select(AnimationEventVfx root)
        {
            var clip = FindClip(root);

            Selection.activeObject = clip;
            EditorGUIUtility.PingObject(clip);
        }

        [Button("Add New", Icon = SdfIconType.Plus, DisplayParameters = false)]
        [HorizontalGroup("Buttons", width: 80)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin button")]
        private void AddNew(AnimationEventVfx root)
        {
            var popupClass = new StringPopup();
            var window = OdinEditorWindow.InspectObjectInDropDown(popupClass);
            popupClass.Callback = (key) =>
            {
                window.Close();
                AddEventToClip(FindClip(root), new AnimationEvent() { functionName = "VFXEvent", stringParameter = key });
            };
        }

        public AnimationClip FindClip(AnimationEventVfx root)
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
        private void DeleteThisOrphanEntry(AnimationEventVfx root)
        {
            root.Clips.Remove(this);
            root.Refresh();
        }
        
        private void CopyToClipboard(AnimEvent ev)
        {
            GUIUtility.systemCopyBuffer = ev.EventName;
        }
#endif

        public bool IsMatch(string searchString)
        {
            if (ClipName == null)
                return false;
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
                    if (!e.functionName.Equals("VFXEvent"))
                        continue;
                    TryAddEvent(e.stringParameter);
                }
            }

            // Mark orphan events
            foreach (var ev in animEvents)
            {
                bool hasMatch = fbxEvents.Any(x => x.stringParameter == ev.EventName);
                ev.IsOrphan = !hasMatch;
            }

            // Update valid events with extra info
            foreach (var ev in animEvents)
            {
                if (ev.IsOrphan)
                    continue;

                var eventOnFBX = fbxEvents.Where(e => e.stringParameter == ev.EventName).First();
                ev.EventTime = eventOnFBX.time / clipLength; // The FBX meta actually stores event timings as percentages. 
            }
        }

        public bool TryGetEvent(string key, out AnimEvent ev)
        {
            for (int i = 0; i < animEvents.Count; i++)
            {
                if (animEvents[i].EventName == key)
                {
                    ev = animEvents[i];
                    return true;
                }
            }

            ev = default;
            return false;
        }

        public bool HasEventWithKey(string eventName)
        {
            return TryGetEvent(eventName, out _);
        }

        public void DeleteEvent(string eventName)
        {
            for (int i = animEvents.Count - 1; i >= 0; i--)
                if (animEvents[i].EventName == eventName)
                    animEvents.RemoveAt(i);
        }

        private void TryAddEvent(string eventName)
        {
            if (!HasEventWithKey(eventName))
                animEvents.Add(new AnimEvent { EventName = eventName });
        }

        [Serializable]
        private class StringPopup
        {
            public string EventName;
            public Action<string> Callback;

            [Button]
            public void Add()
            {
                Callback?.Invoke(EventName);
            }
        }
    }
}