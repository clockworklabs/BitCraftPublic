using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace HexGridUtil
{

    public class DisplayPressedKey : MonoBehaviour
    {
        [SerializeField]
        private TMPro.TMP_Text _text;

        [SerializeField]
        private Image _panel;

        private Coroutine hideCoroutine;

        public void Show(string text)
        {
            Debug.Log($"Show; {text}");
            _panel.gameObject.SetActive(true);
            _text.gameObject.SetActive(true);

            _text.text = text;

            if (this.hideCoroutine != null)
            {
                StopCoroutine(this.hideCoroutine);
            }

            this.gameObject.SetActive(true);
            this.hideCoroutine = StartCoroutine(Hide(2));
        }

        public IEnumerator Hide(float waitSeconds)
        {
            yield return new WaitForSeconds(waitSeconds);

            _panel.gameObject.SetActive(false);
            _text.gameObject.SetActive(false);
        }

        public void HideImmediate()
        {
            this.gameObject.SetActive(false);
        }
    }
}