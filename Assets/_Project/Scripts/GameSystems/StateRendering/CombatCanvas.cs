using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CombatCanvas : MonoBehaviour
{
    public RectTransform damageTextContainerPrefab;
    public Slider healthBar;
    public int sliderMax;
    public int sliderValue;
    public TMP_Text text;

    public void UpdateSlider(Color color)
    {
        healthBar.minValue = 0;
        healthBar.maxValue = sliderMax;
        healthBar.value = sliderValue;
        healthBar.fillRect.GetComponent<Image>().color = color;
        text.text = $"{{0}} / {{1}}|~{sliderValue}|~{sliderMax}";
    }
}