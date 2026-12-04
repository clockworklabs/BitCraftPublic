using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BitCraft.Audio
{
    [Serializable]
    public class FootstepAudio
    {
        public struct Foot
        {
            public Transform Transform;
            public bool Armed;
            public AudioInstance Audio;
        }

        [ShowIf("@this.animAudio == null")]
        public AnimationAudio animAudio;

        [SerializeField]
        [BoxGroup("Feet")]
        private List<Transform> footTransforms;

        [SerializeField]
        [ReadOnly]
        [VerticalGroup("Main", VisibleIf = "FootTransformListIsPopulated")]
        [HorizontalGroup("Main/FootstepTrigger")]
        [VerticalGroup("Main/FootstepTrigger/Fields")]
        private Vector3 feetCenter;

        [SerializeField]
        [Range(-.5f, .5f)]
        [VerticalGroup("Main/FootstepTrigger/Fields")]
        private float footstepTriggerHeight = .1f;

        [BoxGroup("Main/Debugging")]
        [ShowInInspector]
        private bool debugDraw;

        [ShowInInspector]
        [BoxGroup("Main/Debugging")]
        [Range(0.01f, 2.0f)]
        [ShowIf("debugDraw")]
        [Indent(2)]
        private float footSphereSize = 0.5f;

        public List<Transform> FootTransforms => footTransforms;

        private AnimationSFX SFX => animAudio == null ? null : animAudio.SFX;
        private Transform transform => animAudio == null ? null : animAudio.transform;

        private List<Foot> feet;

        private IEntity _entity;

        public void Start(IEntity entity)
        {
            _entity = entity;
            if (SFX == null || SFX.footsteps == null || !SFX.footsteps.FootstepsEnabled)
                return;

            if (footTransforms?.Count > 0 && footTransforms[0] == null)
            {
                Debug.LogError($"{transform.name} is missing foot transforms for its footstep audios. Please fix.");
                return;
            }
            CreateFootStructs();
        }

        public void UpdateFootsteps()
        {
            if (!SFX.footsteps?.FootstepsEnabled ?? false)
                return;
            if (feet == null)
                return;

            for (int i = 0; i < feet.Count; i++)
            {
                Foot foot = feet[i];
                Vector3 footLocal = transform.InverseTransformPoint(feet[i].Transform.position);
                bool aboveArmingPlane = footLocal.y > feetCenter.y + footstepTriggerHeight;

                if (!aboveArmingPlane && foot.Armed)
                {
                    foot.Audio.Play();
                    foot.Audio.SetVolume(Audio.GetAudioVolumeForEntity(_entity?.EntityId ?? 0));
                }
                foot.Armed = aboveArmingPlane;

                feet[i] = foot;
            }
        }

        public void Cleanup()
        {
            if (feet == null)
                return;

            for (int i = 0; i < feet.Count; i++)
                feet[i].Audio.StopAndRelease();
        }

        private void CreateFootStructs()
        {
            if (footTransforms == null)
                return;

            feet = new List<Foot>(footTransforms.Count);
            for (int i = 0; i < footTransforms.Count; ++i)
            {
                AudioInstance audio = Audio.CreateInstance(SFX.footsteps.FootstepAudio, transform);
                audio.Follow(footTransforms[i]);
                feet.Add(new Foot { Transform = footTransforms[i], Armed = false, Audio = audio });
            }
        }

        #region Editor + Debugging code
        public void OnDrawGizmos()
        {
            if (!debugDraw)
                return;

            if (footTransforms == null)
                return;

            for (int i = 0; i < footTransforms.Count; i++)
            {
                Gizmos.color = new Color(1.0f, 1.0f, 0, 0.5f);
                if (feet != null)
                    Gizmos.color = feet[i].Armed ? new Color(1.0f, 0.0f, 0, 0.5f) : Gizmos.color;

                Gizmos.DrawSphere(footTransforms[i].transform.position, footSphereSize);
            }

            Gizmos.color = new Color(.4f, .4f, 1.0f, 0.2f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(feetCenter + Vector3.up * footstepTriggerHeight, new Vector3(3, 0, 3));
            Gizmos.matrix = Matrix4x4.identity;
        }

#if UNITY_EDITOR
        [HorizontalGroup("Feet/AutoDetect")]
        [Button("Auto-Detect \"Foot\"", Icon = SdfIconType.Search)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin Button")]
        private void PopulateFeetWithFoot()
        {
            PopulateFeetBySearchingWithSubstring("Foot");
        }

        [HorizontalGroup("Feet/AutoDetect")]
        [Button("Auto-Detect \"Hand\"", Icon = SdfIconType.Search)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin Button")]
        private void PopulateFeetWithHand()
        {
            PopulateFeetBySearchingWithSubstring("Hand");
        }

        private void PopulateFeetBySearchingWithSubstring(string searchTerm)
        {
            if (footTransforms == null)
                footTransforms = new List<Transform>();

            HashSet<Transform> feetSet = new HashSet<Transform>(footTransforms);
            transform.DeepFind(searchTerm, feetSet, true);

            footTransforms = new List<Transform>(feetSet);
            UnityEditor.EditorUtility.SetDirty(animAudio);
        }

        [HorizontalGroup("Main/FootstepTrigger", Width = 100)]
        [Button("Calculate", ButtonHeight = 40)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin Button")]
        private void CalculateTriggerHeight()
        {
            if (footTransforms == null)
                return;

            Vector3 averageLocal = new();
            for (int i = 0; i < footTransforms.Count; i++)
            {
                averageLocal += transform.InverseTransformPoint(footTransforms[i].position);
            }
            averageLocal /= footTransforms.Count;

            feetCenter = averageLocal;
            footstepTriggerHeight = 0.1f;
            UnityEditor.EditorUtility.SetDirty(animAudio);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private bool FootTransformListIsPopulated()
        {
            return footTransforms != null && footTransforms.Count > 0;
        }
#endif
        #endregion

    }
}