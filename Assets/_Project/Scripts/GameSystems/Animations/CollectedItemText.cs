using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CollectedItemText : MonoBehaviour
{
    public Image icon;
    public TMP_Text collectedCountText;
    public TMP_Text collectedItemName;

    public Action OnAnimationComplete;

    public void Complete()
    {
        OnAnimationComplete?.Invoke();
    }
}