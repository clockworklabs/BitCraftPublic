#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;

namespace BitCraft
{
    public class NetworkMessageRecorderWindow : EditorWindow
    {
        private NetworkMessageRecording _networkMessageRecording;
        private Status _status;

#region Unity Messages

        private void OnEnable()
        {
            GameInitializer.OnFullyInitialized += GameInitializer_OnFullyInitialized;
            NetworkMessageRecorder.RecordingSaved += NetworkRecorder_OnRecordingSaved;
            NetworkMessageReplayer.ReplayFinished += NetworkReplayer_OnReplayFinished;
            EditorApplication.playModeStateChanged += EditorApplication_OnplayModeStateChanged;
        }

        private void OnDisable()
        {
            GameInitializer.OnFullyInitialized -= GameInitializer_OnFullyInitialized;
            NetworkMessageRecorder.RecordingSaved -= NetworkRecorder_OnRecordingSaved;
            NetworkMessageReplayer.ReplayFinished -= NetworkReplayer_OnReplayFinished;
            EditorApplication.playModeStateChanged -= EditorApplication_OnplayModeStateChanged;
        }

        private void Update()
        {
            Repaint();
        }

        private void OnGUI()
        {
            DrawRecordElements();
            EditorGUILayout.Space();
            DrawReplayElements();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Status: {{0}}|~{_status}");
        }

#endregion

#region Private Methods

        [MenuItem("BitCraft/Network Recorder")]
        private static void ShowWindow()
        {
            GetWindow<NetworkMessageRecorderWindow>("Network Recorder").Show();
        }

        private void GameInitializer_OnFullyInitialized()
        {
            _status = Status.Ready;
        }

        private void NetworkRecorder_OnRecordingSaved(NetworkMessageRecording networkMessageRecording) => _networkMessageRecording = networkMessageRecording;

        private void NetworkReplayer_OnReplayFinished() => _status = Status.Finished;

        private void EditorApplication_OnplayModeStateChanged(PlayModeStateChange playModeStateChange)
        {
            if (playModeStateChange != PlayModeStateChange.ExitingPlayMode)
            {
                return;
            }

            if (_status == Status.Recording)
            {
                NetworkMessageRecorder.Stop();
            }

            _status = Status.Unavailable;
        }

        private void DrawRecordElements()
        {
            EditorGUILayout.LabelField("Record", EditorStyles.boldLabel);

            EditorGUI.BeginDisabledGroup(_status != Status.Ready && _status != Status.Recording);

            if (_status == Status.Recording)
            {
                EditorGUILayout.LabelField($"Recorded messages: {{0}}|~{NetworkMessageRecorder.MessageCount}");

                if (GUILayout.Button("Stop"))
                {
                    _status = Status.Ready;
                    NetworkMessageRecorder.Stop();
                }
            }
            else if (GUILayout.Button("Start"))
            {
                _status = Status.Recording;
                NetworkMessageRecorder.Record();
            }

            EditorGUI.EndDisabledGroup();
        }

        private void DrawReplayElements()
        {
            EditorGUILayout.LabelField("Replay", EditorStyles.boldLabel);

            if (_status != Status.Replaying && _status != Status.Paused)
            {
                _networkMessageRecording = EditorGUILayout.ObjectField("Recording", _networkMessageRecording, typeof(NetworkMessageRecording), false) as NetworkMessageRecording;
            }

            EditorGUI.BeginDisabledGroup((_status != Status.Ready && _status != Status.Replaying && _status != Status.Paused && _status != Status.Finished) || _networkMessageRecording == null);

            switch (_status)
            {
                case Status.Replaying:
                case Status.Paused:
                    {
                        var progress = NetworkMessageReplayer.Instance.Progress;
                        EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(true, 20), progress, $"{{0}}%|~{Mathf.Round(progress * 100f)}");

                        EditorGUILayout.BeginHorizontal();

                        if (_status == Status.Replaying)
                        {
                            if (GUILayout.Button("Pause"))
                            {
                                _status = Status.Paused;
                                NetworkMessageReplayer.Instance.Pause();
                            }
                        }
                        else if (GUILayout.Button("Resume"))
                        {
                            _status = Status.Replaying;
                            NetworkMessageReplayer.Instance.Resume();
                        }

                        if (GUILayout.Button("Stop"))
                        {
                            _status = Status.Finished;
                            NetworkMessageReplayer.Instance.Stop();
                        }

                        EditorGUILayout.EndHorizontal();
                        break;
                    }
                default:
                    {
                        if (GUILayout.Button("Start"))
                        {
                            _status = Status.Replaying;
                            NetworkMessageReplayer.Instance.Replay(_networkMessageRecording);
                        }

                        break;
                    }
            }

            EditorGUI.EndDisabledGroup();
        }

#endregion

#region Inner Types

        private enum Status
        {
            Unavailable,
            Ready,
            Recording,
            Replaying,
            Paused,
            Finished
        }

#endregion
    }
}

#endif