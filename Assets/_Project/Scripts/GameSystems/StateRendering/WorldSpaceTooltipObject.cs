using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

namespace BitCraft
{
    public class WorldSpaceTooltipObject : MonoBehaviour
    {
        public TextMeshProUGUI TextMesh;

        [Header("Appear animation")]
        public float AppearAnimationDuration = 0.3f;
        public AnimationCurve AppearScaleCurve;
        public AnimationCurve AppearYOffsetCurve;

        [Header("Disappear animation")]
        public float DisappearAnimationDuration = 0.3f;
        public AnimationCurve DisappearScaleCurve;
        public AnimationCurve DisappearYOffsetCurve;

        private Vector3 StartScale;
        private IEnumerator CurAnimation;
        private int LayoutUpdateFrame;

        private float YOffset = 5;
        private float ScaleModifier = 1f;



        private void Awake()
        {
            StartScale = transform.localScale;
        }

        public void SetText(string text)
        {
            TextMesh.text = text;
            UpdateLayout();
        }

        private void OnEnable()
        {
            AnimateAppear();
            UpdateLayout();
        }

        public void AnimateAppear()
        {
            StartCoroutine(CurAnimation = AnimateAppearCoroutine());
        }

        private IEnumerator AnimateAppearCoroutine()
        {
            if (AppearAnimationDuration < 0.01f)
            {
                yield break;
            }

            var pos = transform.localPosition;
            for (float time = Time.deltaTime; time < AppearAnimationDuration; time += Time.deltaTime)
            {
                float t = time / AppearAnimationDuration;

                float s = AppearScaleCurve.Evaluate(t);
                transform.localScale = StartScale * (ScaleModifier * s);

                pos.y = YOffset * AppearYOffsetCurve.Evaluate(t);
                transform.localPosition = pos;

                yield return null;
            }

            transform.localScale = StartScale * ScaleModifier;
            pos.y = YOffset;
            transform.localPosition = pos;
            CurAnimation = null;
        }

        public void AnimateDisappear()
        {
            StartCoroutine(CurAnimation = AnimateDisappearCoroutine());
        }

        public IEnumerator AnimateDisappearCoroutine()
        {
            if (DisappearAnimationDuration < 0.01f)
            {
                yield break;
            }

            var pos = transform.localPosition;
            for (float time = Time.deltaTime; time < DisappearAnimationDuration; time += Time.deltaTime)
            {
                float t = time / DisappearAnimationDuration;

                float s = DisappearScaleCurve.Evaluate(t);
                transform.localScale = StartScale * (ScaleModifier * s);

                pos.y = YOffset * DisappearYOffsetCurve.Evaluate(t);
                transform.localPosition = pos;

                yield return null;
            }

            transform.localScale = StartScale * ScaleModifier;
            pos.y = YOffset;
            transform.localPosition = pos;
            CurAnimation = null;
        }

        public void SetYOffset(float offset)
        {
            if (Mathf.Abs(offset - YOffset) < 0.001f)
            {
                return;
            }

            YOffset = offset;
            if (CurAnimation == null) // Otherwise animation coroutine will set it
            {
                var pos = transform.localPosition;
                pos.y = offset;
                transform.localPosition = pos;
            }
        }

        public void SetScaleModifier(float scale)
        {
            if (Mathf.Abs(scale - ScaleModifier) < 0.001f)
            {
                return;
            }

            ScaleModifier = scale;
            if (CurAnimation == null) // Otherwise animation coroutine will set it
            {
                transform.localScale = StartScale * scale;
            }
        }



        private void UpdateLayout()
        {
            if (Time.frameCount == LayoutUpdateFrame)
            {
                return;
            }

            LayoutUpdateFrame = Time.frameCount;
            StartCoroutine(UpdateLayoutDelayed());
        }

        private IEnumerator UpdateLayoutDelayed()
        {
            yield return null;
            LayoutRebuilder.MarkLayoutForRebuild(TextMesh.transform.parent as RectTransform); //Because UGUI and TMPro don't play well together
        }
    }
}
