using UnityEngine;
using UnityEngine.UI;

namespace BitCraft
{
    /// <summary>
    /// Base progress bar panel. Shows/hides automatically based on progress value.
    /// Subclasses subscribe to domain-specific progress events.
    /// </summary>
    public class T_LoadingProgressPanel : T_Panel
    {
        public Image LoadingBarImage;

        public void UpdateProgress(float f)
        {
            if (f >= 1)
            {
                if (Visible)
                {
                    Hide();
                }
            }
            else
            {
                LoadingBarImage.fillAmount = f;

                if (!Visible)
                {
                    Show();
                }
            }
        }
    }
}