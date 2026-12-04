using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using System.Linq;

namespace BitCraft
{
    //Root rotation doesn't work well with transition durations. Since we only get rotation deltas, anything that modifies animations frame-to-frame will lead ot under-rotation.
    //The point of this post-processor is to copy animation's root rotation into a custom curve, which would give us access to an absolute value that can be used to precisely rotate character
    public class FbxPlayerRootRotationPostprocessor : AssetPostprocessor
    {
        public override uint GetVersion()
        {
            return 3;
        }

        public void OnPostprocessAnimation(GameObject go, AnimationClip clip)
        {
            if (!assetPath.StartsWith("Assets/_Project/StaticAssets/FBXs/Character") &&
                !assetPath.StartsWith("Assets\\_Project\\StaticAssets\\FBXs\\Character"))
            {
                //Right now only character uses root rotation
                return;
            }
            if (!clip.hasMotionCurves)
            {
                //Clip doesn't have root motion enabled
                return;
            }

            //Get root rotation curves
            var animationCurveType = typeof(Transform);
            var cx = AnimationUtility.GetEditorCurve(clip, new EditorCurveBinding() { path = "Armature_Player/root", propertyName = "m_LocalRotation.x", type = animationCurveType });
            var cy = AnimationUtility.GetEditorCurve(clip, new EditorCurveBinding() { path = "Armature_Player/root", propertyName = "m_LocalRotation.y", type = animationCurveType });
            var cz = AnimationUtility.GetEditorCurve(clip, new EditorCurveBinding() { path = "Armature_Player/root", propertyName = "m_LocalRotation.z", type = animationCurveType });
            var cw = AnimationUtility.GetEditorCurve(clip, new EditorCurveBinding() { path = "Armature_Player/root", propertyName = "m_LocalRotation.w", type = animationCurveType });
            if (cx == null || cy == null || cz == null || cw == null)
            {
                if (cx != null || cy != null || cz != null || cw != null)
                {
                    context.LogImportWarning($"Asset {assetPath} has animation clip {clip.name} that defines some, but not all, root rotation curves (Armature_Player/root - m_LocalRotation.[x,y,z,w]). " +
                        $"{nameof(FbxPlayerRootRotationPostprocessor)} cannot generate root rotation curve unless all rotation components are keyed.", go);
                }
                return;
            }

            //Sample rotation curves and create a new curve called "RootRotationY" that will effectively have the same data, but that we can use as an absolute value instead of Animator.deltaAngle
            var framerate = clip.frameRate;
            int frames = Mathf.RoundToInt(clip.length * framerate);
            const float TANGENT_FRAME_OFFSET = 0.05f;
            float tangentTimeOffset = TANGENT_FRAME_OFFSET / framerate;

            float EvaluateRotation(float t)
            {
                return new Quaternion(cx.Evaluate(t), cy.Evaluate(t), cz.Evaluate(t), cw.Evaluate(t)).eulerAngles.y;
            }

            //Having previous and next values allows us to reduce number of keys by skipping frames where value doesn't change
            float prevVal = EvaluateRotation(0f);
            float curVal = prevVal;
            float nextVal = prevVal;
            float prevKeyRightTan = 0f;
            AnimationCurve c = new AnimationCurve();
            for (int i = 0; i <= frames; i++)
            {
                prevVal = curVal;
                curVal = nextVal;
                nextVal = EvaluateRotation((i + 1) / framerate); //AnimationCurves clamp evaluations, so it's ok if this is frames+1
                nextVal = curVal + Mathf.DeltaAngle(curVal, nextVal); //Quaternion.eulerAngles always returns values in [0..360] range. This calculation prevents rotation from "jumping" when going below 0*

                //We could try and get tangents from root rotation, but I'm not sure how well quaternion tangents would translate to Euler space. Calculating them seems easier
                float prevTanVal = curVal + Mathf.DeltaAngle(curVal, EvaluateRotation((i - TANGENT_FRAME_OFFSET) / framerate)); //AnimationCurves clamp evaluations, so this is ok
                float nextTanVal = curVal + Mathf.DeltaAngle(curVal, EvaluateRotation((i + TANGENT_FRAME_OFFSET) / framerate));
                float leftTan = -(prevTanVal - curVal) / tangentTimeOffset;
                float rightTan = (nextTanVal - curVal) / tangentTimeOffset;

                if (!Mathf.Approximately(prevVal - curVal, curVal - nextVal) || !Mathf.Approximately(prevKeyRightTan, -leftTan) || !Mathf.Approximately(prevKeyRightTan, rightTan) || 
                    i == 0 || i == frames) //Only key first and last frames and any significant value changes
                {
                    var k = new Keyframe(i / framerate, curVal, leftTan, rightTan);
                    c.AddKey(k);
                }

                prevKeyRightTan = rightTan;
            }
            clip.SetCurve("", typeof(Animator), "RootRotationY", c); //Add animation curve to this clip. Curve will NOT show up under "Curves" section in inspector, but will instead be baked into Animation

            ////Add events with start and end root rotation values
            //var events = AnimationUtility.GetAnimationEvents(clip).Where(a => a.functionName != "AnimatorRootRotationStateEnter" && a.functionName != "AnimatorRootRotationStateExit").ToList();
            //events.Add(new AnimationEvent()
            //{
            //    functionName = "AnimatorRootRotationStateEnter",
            //    floatParameter = EvaluateRotation(0f),
            //    time = 0f,
            //});
            //events.Add(new AnimationEvent()
            //{
            //    functionName = "AnimatorRootRotationStateExit",
            //    floatParameter = EvaluateRotation(clip.length),
            //    time = clip.length - 0.01f,
            //});
            //AnimationUtility.SetAnimationEvents(clip, events.ToArray());
        }
    }
}
