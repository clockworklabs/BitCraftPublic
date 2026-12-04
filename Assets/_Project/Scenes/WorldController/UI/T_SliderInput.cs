using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace BitCraft
{
    public class T_SliderInput : MonoBehaviour
    {
        public Slider Slider;

        public TMP_InputField InputField;

        public UnityEvent SliderEvent;

        public void OnEnable()
        {
            Slider.onValueChanged.AddListener(OnSliderValueChanged);
            InputField.SetTextWithoutNotify(((int)Slider.value).ToString());
        }

        public void OnDisable()
        {
            Slider.onValueChanged.RemoveListener(OnSliderValueChanged);
        }

        public void OnSliderValueChanged(float value)
        {
            SliderEvent?.Invoke();
            InputField.SetTextWithoutNotify(((int)value).ToString());
        }

        public void SetValueWithoutNotify(float value)
        {
            Slider.SetValueWithoutNotify(value);
            InputField.SetTextWithoutNotify(((int)value).ToString());
        }

        public void UpdateValueFromInputField()
        {
            Slider.value = int.Parse(InputField.text);
        }
    }
}