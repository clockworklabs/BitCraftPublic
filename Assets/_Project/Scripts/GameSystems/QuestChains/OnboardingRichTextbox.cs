using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    [Serializable]
    public class OnboardingRichTextbox
    {
        [SerializeField, TextArea, HorizontalGroup, HideLabel]
        private string text;

        public string GetParsedText()
        {
            return TextWildcards.Parse(text);
        }

        public string GetRawText()
        {
            return text;
        }

        public void SetRawText(string rawText)
        {
            text = rawText;
        }

        public bool IsNullOrEmpty()
        {
            return string.IsNullOrEmpty(text);
        }
    }
}