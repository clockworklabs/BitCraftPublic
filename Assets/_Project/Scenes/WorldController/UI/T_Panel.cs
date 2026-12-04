using System;
using UnityEngine;

namespace BitCraft
{
    [RequireComponent(typeof(CanvasGroup))]
    public class T_Panel : MonoBehaviour
    {
        public CanvasGroup CG;

        public bool Visible => Mathf.Approximately(CG.alpha, 1);

        public virtual void Awake()
        {
            if (!CG) CG = GetComponent<CanvasGroup>();
        }

        public void Show()
        {
            CG.alpha = 1;
            CG.interactable = CG.blocksRaycasts = true;
        }

        public void Hide()
        {
            CG.alpha = 0;
            CG.interactable = CG.blocksRaycasts = false;
        }

        public void SetVisible(bool visible)
        {
            if (visible) Show();
            else Hide();
        }
    }
}