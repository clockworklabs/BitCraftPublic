using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace BitCraft
{
    [Serializable]
    public struct CarouselItem
    {
        public int Id;
        public string Label;
        public Texture2D Texture;
    }

    public class T_CarouselInput : MonoBehaviour
    {
        public Button LeftButton;
        public Button RightButton;
        public TextMeshProUGUI DisplayText;
        public RawImage DisplayImage;

        public UnityEvent OnValueChanged;

        private readonly List<CarouselItem> _items = new();
        private int _currentIndex;

        public int CurrentIndex => _currentIndex;

        public void OnEnable()
        {
            LeftButton.onClick.AddListener(OnLeftClicked);
            RightButton.onClick.AddListener(OnRightClicked);
        }

        public void OnDisable()
        {
            LeftButton.onClick.RemoveListener(OnLeftClicked);
            RightButton.onClick.RemoveListener(OnRightClicked);
        }

        public void SetItems(List<CarouselItem> items)
        {
            _items.Clear();
            _items.AddRange(items);
            _currentIndex = 0;
            UpdateDisplay();
        }

        public int GetSelectedId()
        {
            if (_items.Count == 0) return 0;
            return _items[_currentIndex].Id;
        }

        public void SetSelectedIndex(int index)
        {
            if (_items.Count == 0) return;
            _currentIndex = Mathf.Clamp(index, 0, _items.Count - 1);
            UpdateDisplay();
        }

        private void OnLeftClicked()
        {
            if (_items.Count == 0) return;
            _currentIndex = (_currentIndex - 1 + _items.Count) % _items.Count;
            UpdateDisplay();
            OnValueChanged?.Invoke();
        }

        private void OnRightClicked()
        {
            if (_items.Count == 0) return;
            _currentIndex = (_currentIndex + 1) % _items.Count;
            UpdateDisplay();
            OnValueChanged?.Invoke();
        }

        private void UpdateDisplay()
        {
            if (_items.Count == 0)
            {
                if (DisplayText != null) DisplayText.text = "---";
                if (DisplayImage != null) DisplayImage.enabled = false;
                return;
            }

            var item = _items[_currentIndex];

            if (item.Texture != null && DisplayImage != null)
            {
                // Show image, hide text
                DisplayImage.texture = item.Texture;
                DisplayImage.enabled = true;
                if (DisplayText != null) DisplayText.text = "";
            }
            else if (DisplayText != null)
            {
                // Show text, hide image
                DisplayText.text = item.Label;
                DisplayText.ForceMeshUpdate();
                if (DisplayImage != null) DisplayImage.enabled = false;
            }
        }
    }
}
