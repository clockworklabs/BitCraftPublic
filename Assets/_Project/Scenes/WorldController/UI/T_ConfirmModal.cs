using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BitCraft
{
    public class T_ConfirmModal : T_Panel
    {
        [Header("UI")]
        public TMP_Text TitleText;
        public TMP_Text BodyText;
        public Button ConfirmButton;
        public Button CancelButton;

        private Action _onConfirm;
        private Action _onCancel;

        public static T_ConfirmModal Instance;

        public override void Awake()
        {
            base.Awake();
            Instance = this;

            ConfirmButton.onClick.AddListener(Confirm);
            CancelButton.onClick.AddListener(Cancel);

            Hide();
        }

        public void Open(string title, string body, Action onConfirm, Action onCancel = null)
        {
            _onConfirm = onConfirm;
            _onCancel = onCancel;

            if (TitleText) TitleText.text = title ?? "Confirm";
            if (BodyText) BodyText.text = body ?? "";

            Show();
        }

        public void Close()
        {
            Hide();
            _onConfirm = null;
            _onCancel = null;
        }

        private void Confirm()
        {
            var cb = _onConfirm;
            Close();
            cb?.Invoke();
        }

        private void Cancel()
        {
            var cb = _onCancel;
            Close();
            cb?.Invoke();
        }
    }
}