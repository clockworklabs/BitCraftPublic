using System;
using System.Collections;
using UnityEngine;
using random = UnityEngine.Random;

public class AnimatedResource : MonoBehaviour
{
    [Serializable]
    public class ResourceEvent
    {
        public string animationTrigger;
        public VfxEvent[] vfxList;

        public void PlayVfx(int animationCallbackIndex, Vector3 playerPosition)
        {
            // TODO

            // foreach (VfxEvent vfx in vfxList)
            // {
            //     if (vfx.animationCallbackIndex == animationCallbackIndex)
            //     {
            //         var vfxInstance = EffectsManager.Shared.Play(vfx.vfxId);
            //         var rtp = vfxInstance.GetComponent<ReturnToPool>();
            //         if (rtp != null)
            //         {
            //             rtp.Setup(vfx.vfxId, vfx.duration);
            //         }
            //
            //         vfxInstance.transform.position = vfx.vfxNode.transform.position;
            //         vfxInstance.transform.rotation = vfx.vfxNode.transform.rotation;
            //         if (vfx.facePlayer)
            //         {
            //             Vector3 delta = playerPosition - vfxInstance.transform.position;
            //             delta.y = 0f;
            //             vfxInstance.transform.forward = delta;
            //         }
            //     }
            // }
        }

    }

    [Serializable]
    public class VfxEvent
    {
        public string vfxId;
        public Transform vfxNode;
        public int animationCallbackIndex = -1;
        public bool facePlayer = true;
        public float duration = 0f;
    }

    [SerializeField]
    protected ResourceEvent OnExtractEvent;

    [SerializeField]
    protected ResourceEvent OnDepleteEvent;

    protected Vector3 _playerPosition;

    protected GameObject _resourceModel;


    public void OnDeplete(Vector3 playerPosition, int callbackIndex)
    {
        StartEvent(DepleteAnimation(), OnDepleteEvent, playerPosition, callbackIndex);
    }

    private void StartEvent(IEnumerator coroutine, ResourceEvent resourceEvent, Vector3 playerPosition, int callbackIndex)
    {
        if (_resourceModel == null)
        {
            _resourceModel = transform.GetChild(0).gameObject;
        }

        _playerPosition = playerPosition;

        // Only trigger animations (animator or procedural) for the first callback index
        if (callbackIndex == 0)
        {
            // Play animation via Animation Controller
            if (!string.IsNullOrEmpty(resourceEvent.animationTrigger))
            {
                GetComponentInChildren<Animator>().SetTrigger(resourceEvent.animationTrigger);
            }

            // Play code animation via coroutine
            StartCoroutine(coroutine);
        }

        resourceEvent.PlayVfx(callbackIndex, _playerPosition);
    }

    protected virtual IEnumerator ExtractAnimation()
    {
        yield break;
    }

    protected virtual IEnumerator DepleteAnimation()
    {
        yield break;
    }
}