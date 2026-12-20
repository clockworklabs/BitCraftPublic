#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BitCraft.Spacetime;
using SpacetimeDB;
using SpacetimeDB.BSATN;
using UnityEditor;
using UnityEngine;

namespace BitCraft
{
    public static class NetworkMessageRecorder
    {
        public static event Action<NetworkMessageRecording> RecordingSaved;
        public static int MessageCount => _networkMessages.Count;

        private const string DirectoryPath = "Assets/Ignored/Network Message Recordings";
        private static double _startTime;
        private static NetworkMessageRecording.TableState[] _tableStates;
        private static readonly List<NetworkMessageRecording.NetworkMessage> _networkMessages = new();

#region Private Methods

        private static void SpacetimeService_OnConnect(DbConnection dbConnection, Identity identity, string authToken)
        {
            SpacetimeService.OnConnect -= SpacetimeService_OnConnect;
            SubscribeToWebSocket(dbConnection);
        }

        private static void WebSocket_OnMessage(byte[] message, DateTime timestamp)
        {
            _networkMessages.Add(new NetworkMessageRecording.NetworkMessage
            {
                TimeSinceRecordingStart = Time.timeAsDouble - _startTime,
                Message = message
            });
        }

        private static void SubscribeToWebSocket(DbConnection dbConnection)
        {
            var webSocketField = typeof(DbConnection).GetField("webSocket", BindingFlags.NonPublic | BindingFlags.Instance);
            var webSocketInstance = webSocketField.GetValue(dbConnection);
            var onMessageEvent = webSocketInstance.GetType().GetEvent("OnMessage", BindingFlags.Public | BindingFlags.Instance);
            var handlerMethod = typeof(NetworkMessageRecorder).GetMethod(nameof(WebSocket_OnMessage), BindingFlags.NonPublic | BindingFlags.Static);
            var eventHandler = Delegate.CreateDelegate(onMessageEvent.EventHandlerType, handlerMethod);

            onMessageEvent.AddEventHandler(webSocketInstance, eventHandler);
        }

        private static void UnsubscribeFromWebSocket(DbConnection dbConnection)
        {
            var webSocketField = typeof(DbConnection).GetField("webSocket", BindingFlags.NonPublic | BindingFlags.Instance);
            var webSocketInstance = webSocketField.GetValue(dbConnection);
            var onMessageEvent = webSocketInstance.GetType().GetEvent("OnMessage", BindingFlags.Public | BindingFlags.Instance);
            var handlerMethod = typeof(NetworkMessageRecorder).GetMethod(nameof(WebSocket_OnMessage), BindingFlags.NonPublic | BindingFlags.Static);
            var eventHandler = Delegate.CreateDelegate(onMessageEvent.EventHandlerType, handlerMethod);

            onMessageEvent.RemoveEventHandler(webSocketInstance, eventHandler);
        }

        private static NetworkMessageRecording.TableState[] GetTableStates(DbConnection dbConnection)
        {
            // var clientDBField = typeof(DbConnection).GetField("clientDB", BindingFlags.NonPublic | BindingFlags.Instance);
            // var tablesField = typeof(ClientCache).GetField("tables", BindingFlags.NonPublic | BindingFlags.Instance);
            //
            // var clientDBFieldInstance = clientDBField.GetValue(dbConnection);
            // var tables = tablesField.GetValue(clientDBFieldInstance) as Dictionary<string, IRemoteTableHandle>;
            // var tablesArray = tables.ToArray();
            // var tableStates = new NetworkMessageRecording.TableState[tablesArray.Length];
            //
            // for (var i = 0; i < tablesArray.Length; i++)
            // {
            //     var (tableName, table) = tablesArray[i];
            //     var iterEntriesMethod = typeof(IRemoteTableHandle).GetMethod("IterEntries", BindingFlags.NonPublic | BindingFlags.Instance);
            //     var entries = iterEntriesMethod.Invoke(table, new object[] { }) as IEnumerable<KeyValuePair<byte[], IStructuralReadWrite>>;
            //     var entriesArray = entries.ToArray();
            //     var rows = new NetworkMessageRecording.TableRowState[entriesArray.Length];
            //
            //     for (var j = 0; j < entriesArray.Length; j++)
            //     {
            //         rows[j] = new NetworkMessageRecording.TableRowState { Bytes = entriesArray[j].Key };
            //     }
            //
            //     tableStates[i] = new NetworkMessageRecording.TableState
            //     {
            //         Name = tableName,
            //         Rows = rows,
            //     };
            // }
            //
            // return tableStates.ToArray();
            Debug.LogWarning("NetworkMessageRecorder.GetTableStates called, but this method's implementation has been removed and will return null due to use of deprecated SpacetimeDB API.");
            return null;
        }

#endregion

#region Public Methods

        public static void Record()
        {
            _startTime = Time.timeAsDouble;
            _networkMessages.Clear();

            if (SpacetimeService.conn == null)
            {
                SpacetimeService.OnConnect += SpacetimeService_OnConnect;
                return;
            }

            //_tableStates = GetTableStates(SpacetimeService.conn);
            SubscribeToWebSocket(SpacetimeService.conn);
        }

        public static void Stop()
        {
            _startTime = 0;
            UnsubscribeFromWebSocket(SpacetimeService.conn);

            if (_networkMessages.Count == 0)
            {
                return;
            }

            var networkRecording = NetworkMessageRecording.Create(_tableStates, _networkMessages.ToArray());

            Directory.CreateDirectory(DirectoryPath);
            AssetDatabase.CreateAsset(networkRecording, Path.Combine(DirectoryPath, $"{{0}}.asset|~{DateTime.Now:yyMMdd-HHmm}"));
            Debug.Log($"Saved recording in {DirectoryPath}");

            RecordingSaved?.Invoke(networkRecording);
        }

#endregion
    }
}

#endif