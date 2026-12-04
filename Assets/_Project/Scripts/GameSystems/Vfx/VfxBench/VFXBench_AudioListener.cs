using System.Collections;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BitCraft
{
    public class VFXBench_AudioListener : MonoBehaviour
    {
#if UNITY_EDITOR
        void Update()
        {
            var cams = SceneView.GetAllSceneCameras();
            if (cams != null && cams[0] != null)
            {
                var camTransform = cams[0].transform;
                transform.position = camTransform.position;
                transform.rotation = camTransform.rotation;
            }
        }
#endif
    }
}