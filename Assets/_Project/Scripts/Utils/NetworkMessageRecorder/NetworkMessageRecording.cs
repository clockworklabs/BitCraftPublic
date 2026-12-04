using System;
using UnityEngine;

namespace BitCraft
{
    public class NetworkMessageRecording : ScriptableObject
    {
        [field: SerializeField]
        public TableState[] TableStates { get; private set; }

        [field: SerializeField]
        public NetworkMessage[] NetworkMessages { get; private set; }

        public static NetworkMessageRecording Create(TableState[] tableStates, NetworkMessage[] networkMessages)
        {
            var instance = CreateInstance<NetworkMessageRecording>();
            instance.TableStates = tableStates;
            instance.NetworkMessages = networkMessages;

            return instance;
        }


        [Serializable]
        public struct NetworkMessage
        {
            public double TimeSinceRecordingStart;
            public byte[] Message;
        }

        [Serializable]
        public struct TableState
        {
            public string Name;
            public TableRowState[] Rows;
        }

        [Serializable]
        public struct TableRowState
        {
            public byte[] Bytes;
        }
    }
}