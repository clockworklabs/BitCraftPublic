using Sirenix.OdinInspector;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using UnityEditor;
using System;

#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace BitCraft.Audio
{
    public class AnimationSFX : ScriptableObject
    {
        [PreviewField(Height = 50), LabelText("@Entity?.name"), PropertyOrder(-2)]
        public GameObject Entity;

        [ShowIf("@this.Initialized")]
        [TabGroup("SFXType", "Loops", SdfIconType.ArrowClockwise, TextColor = "green")]
        [InlineProperty, HideLabel]
        public AnimationLoopAudio loopAudio;

        [ShowIf("@this.Initialized")]
        [TabGroup("SFXType", "Events", SdfIconType.PlayFill, TextColor = "blue")]
        [InlineProperty, HideLabel]
        public AnimationEventAudio eventClips;

        [ShowIf("@this.Initialized")]
        [TabGroup("SFXType", "Footsteps", SdfIconType.ArrowsMove, TextColor = "magenta")]
        [InlineProperty, HideLabel]
        public FootstepAudioData footsteps;

        [HideInInspector]
        public bool Initialized = false;

        public Animator Animator => Entity.GetComponentInChildren<Animator>();
        public static event Action<GameObject> OnModelImported;

        [ShowIf("@!this.Initialized")]
        [InfoBox("This object has not been initialized properly. Please Initialize!", visibleIfMemberName: "@!this.Initialized")]
        [Button]
        public void Initialize()
        {
            if (!Entity)
            {
                Debug.LogError($"Unable to initialize AnimationSFX '{name}'. Entity gameobject is null.");
                return;
            }

            if (!Animator)
            {
                Debug.LogError($"Unable to initialize AnimationSFX '{name}'. Unable to find Animator from Entity.");
                return;
            }

            loopAudio = new AnimationLoopAudio(this);
            eventClips = new AnimationEventAudio(this);
            footsteps = new FootstepAudioData(this);
            Initialized = true;
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

#if UNITY_EDITOR
        [Button("Open Prefab", Icon = SdfIconType.Folder, Stretch = false, ButtonAlignment = 1)]
        [PropertyOrder(-1)]
        public void OpenPrefab()
        {
            if (!Entity)
                return;

            var audioComponent = Entity.GetComponentInChildren<AnimationAudio>();
            if (!audioComponent)
                return;

            string assetPath = AssetDatabase.GetAssetPath(Entity);
            var stage = PrefabStageUtility.OpenPrefab(assetPath);

            var transformToPing = stage.prefabContentsRoot.GetComponentInChildren<AnimationAudio>().transform;
            Selection.activeTransform = transformToPing;
            EditorGUIUtility.PingObject(transformToPing);
        }

        public static void NotifyOnModelImported(GameObject obj)
        {
            OnModelImported?.Invoke(obj);
        }
#endif
    }
}