using UnityEngine;
using UnityEngine.UI;

public class HexCellHighlight : MonoBehaviour
{
    public RectTransform RectTransform => GetComponentInChildren<RectTransform>();
    public Image Image => GetComponentInChildren<Image>();

    private void Update()
    {
        transform.localScale = Vector3.one + Vector3.one * (0.12f * Mathf.Sin(Time.time * 2));
    }
}