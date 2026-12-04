using System;
using System.Collections;
using System.Collections.Generic;
using BitCraft.VFX;
using TMPro;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BitCraft
{
    public class LevelupTextCanvas : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text text;

        [SerializeField]
        private Transform rotationRoot;

        public void Setup(string icon, int level, bool localPlayer)
        {
            if (localPlayer)
            {
                rotationRoot.gameObject.SetActive(false);
                return;
            }

            rotationRoot.gameObject.SetActive(true);

            var isEscapedString = icon.Length >= 2 && icon.StartsWith(@"\u");
            var isSingleChar = icon.Length == 1;

            if (!isEscapedString && !isSingleChar)
            {
                text.text = "";
                return;
            }

            var iconChar = isEscapedString
                ? (char)(int.Parse(icon.Substring(2), System.Globalization.NumberStyles.HexNumber))
                : icon[0];

            text.text = $"<font=\"Icons SDF\">{iconChar}</font><size=70%>{level}</size>";
        }

        private void Update()
        {
            var cam = CameraController.Instance != null ? CameraController.Instance.Camera : null;

#if UNITY_EDITOR
            if (cam == null)
            {
                var cams = SceneView.GetAllSceneCameras();
                if (cams != null)
                {
                    cam = cams[0];
                }
            }
#endif

            if (cam != null)
            {
                var camToThis = rotationRoot.position - cam.transform.position;
                rotationRoot.forward = camToThis;
            }
        }
    }
}