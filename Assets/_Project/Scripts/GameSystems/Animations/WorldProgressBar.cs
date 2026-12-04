using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WorldProgressBar : MonoBehaviour
{
    public float duration;

    public bool inverse;

    public Slider slider;
    public TMP_Text timeRemaining;
    public TMP_Text title;

    public double Fraction
    {
        get => slider.value;
        set
        {
            slider.value = (float)value;
            var time = duration * (inverse ? value : 1 - value);
            var t = TimeSpan.FromSeconds(time);
            var timeString = (t.Days > 0 ? t.Days + "d " : "") + (t.Hours > 0 ? t.Hours + "h " : "0h ") +
                             (t.Minutes > 0 ? t.Minutes + "m " : "0m ") + (t.Seconds > 0 ? t.Seconds + "s " : "0s");
            timeRemaining.text = $"<style=h2><size=150>{timeString}</size></style>";
        }
    }

    private void Awake()
    {
        Fraction = 0;
    }
}