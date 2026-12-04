using System;
using System.Net.NetworkInformation;
using BitCraft.Spacetime;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft.DeveloperTools
{
    public class ExceptionIndicatorTool : IDeveloperTool
    {
        private static ExceptionIndicatorTool Instance;
        public static bool IsSuppressed { get; private set; }

        public bool IsEnabled => true;
        string IDeveloperTool.Name => nameof(ExceptionIndicatorTool);
        KeyCode IDeveloperTool.Hotkey => KeyCode.F5; //Doesn't matter

        private bool HadExceptions;
        private float LastClickTimestamp;

        public ExceptionIndicatorTool()
        {
            Application.logMessageReceivedThreaded += Application_logMessageReceivedThreaded;
            Instance = this;
        }

        public static void ToggleSuppressed()
        {
            IsSuppressed = !IsSuppressed;
            Instance.HadExceptions = false;
        }

        private void Application_logMessageReceivedThreaded(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Exception && !IsSuppressed)
            {
                HadExceptions = true;
            }
        }

        void IDeveloperTool.OnToggle() { }
        public void DoUpdate() { }
        public void DoGUI()
        {
            if (HadExceptions)
            {
                const float W_RATIO = 1.5f / 10f;
                const float H_RATIO = 1.1f / 10f;
                var w = Screen.width;
                var h = Screen.height;
                var rect = new Rect(0f, 20f, w * W_RATIO, h * H_RATIO);
                var style = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };

                GUI.backgroundColor = Color.black;
                GUI.contentColor = Color.red;

                //Make background less transparent
                GUI.Box(rect, "");
                GUI.Box(rect, "");

                if (GUI.Button(rect, "!!! Exception occurred !!!\r\nThings may be broken now or later.\r\nConsider uploading your log file.\r\nDouble click to dismiss.\r\n (This message only exists in dev builds)", style))
                {
                    if (Time.time - LastClickTimestamp < 1f)
                    {
                        HadExceptions = false;
                    }
                    LastClickTimestamp = Time.time;
                }

                GUI.contentColor = Color.white;
                GUI.backgroundColor = Color.white;
            }
        }
    }
}
