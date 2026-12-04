using System;
using System.Collections;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Serialization;

namespace BitCraft.VFX
{
    [SelectionBase]
    public class VFXBench_Animator : MonoBehaviour
    {
        [HideInInspector]
        public bool loop = true;

        public TMP_Text floorText;

        public Animator animator;

        [ValueDropdown("GetClips"), OnValueChanged("ClipChanged")]
        public AnimationClip clip;

        [Range(0, 2.0f), OnValueChanged("TimeScaleChanged"), HorizontalGroup("Timescale")]
        public float timeScale = 1.0f;

        private PlayableGraph graph;
        private AnimationClipPlayable clipPlayable;

        private IEnumerable<AnimationClip> GetClips()
        {
            return !animator ? null : animator.runtimeAnimatorController.animationClips;
        }

#if UNITY_EDITOR
        private void ClipChanged()
        {
            if (clip && floorText != null)
            {
                floorText.text = clip.name;
                UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(floorText);
            }
        }
#endif

        private void TimeScaleChanged()
        {
            Time.timeScale = timeScale;
        }

        [Button("", Icon = SdfIconType.ArrowClockwise)]
        [HorizontalGroup("Timescale", width: 30)]
        private void ResetTimescale()
        {
            timeScale = 1.0f;
            TimeScaleChanged();
        }

        [Button("", Icon = SdfIconType.Pause)]
        [HorizontalGroup("Timescale", width: 30)]
        private void PauseTimescale()
        {
            timeScale = 0.0f;
            TimeScaleChanged();
        }

        [Button("Loop", ButtonSizes.Medium, Icon = SdfIconType.PlayFill), HideIf("loop"), GUIColor("Green")]
        [HorizontalGroup("Controls")]
        private void Loop()
        {
            loop = true;
        }

        [Button("Stop Loop", ButtonSizes.Medium, Icon = SdfIconType.StopFill), ShowIf("loop"), GUIColor("Red")]
        [HorizontalGroup("Controls")]
        private void StopLoop()
        {
            loop = false;
        }

        private void Awake()
        {
            if (floorText != null)
            {
                floorText.text = clip.name;
            }
        }

        private void OnEnable()
        {
            StartCoroutine(LoopClip());
        }

        private void Reset()
        {
            animator = GetComponentInChildren<Animator>();
        }

        private IEnumerator LoopClip()
        {
            while (true)
            {
                PlayClip();

                yield return new WaitForSeconds(clip.length);

                if (clip.isLooping && !loop)
                    graph.Stop();

                yield return new WaitUntil(() => loop);
            }
        }

        private void PlayClip()
        {
            if (graph.IsValid())
                graph.Destroy();

            graph = PlayableGraph.Create();
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var playableOutput = AnimationPlayableOutput.Create(graph, "Animation", animator);
            clipPlayable = AnimationClipPlayable.Create(graph, clip);
            playableOutput.SetSourcePlayable(clipPlayable);

            graph.Play();
        }
    }
}