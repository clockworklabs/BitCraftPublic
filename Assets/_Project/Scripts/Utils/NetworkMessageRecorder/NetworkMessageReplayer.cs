#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BitCraft.Spacetime;
using SpacetimeDB;
using SpacetimeDB.BSATN;
using UnityEngine;

namespace BitCraft
{
    public class NetworkMessageReplayer : MonoBehaviour
    {
        public static NetworkMessageReplayer Instance => FindOrCreateInstance();
        public static event Action ReplayFinished;
        public float Progress => (float)(_totalMessages - _networkMessages.Count) / _totalMessages;

        private static NetworkMessageReplayer _instance;
        private double _startTime;
        private double _elapsedTimeAtPause;
        private int _totalMessages;
        private readonly Queue<NetworkMessageRecording.NetworkMessage> _networkMessages = new();
        private readonly MethodInfo _onMessageReceivedMethod = GetOnMessageReceivedMethod();

#region Unity Messages

        private void Update()
        {
            if (_startTime == 0)
            {
                return;
            }

            var timeSinceReplayingStart = Time.timeAsDouble - _startTime + _elapsedTimeAtPause;

            while (_networkMessages.Peek().TimeSinceRecordingStart <= timeSinceReplayingStart)
            {
                _onMessageReceivedMethod.Invoke(SpacetimeService.conn, new object[] { _networkMessages.Dequeue().Message, DateTime.Now });

                if (_networkMessages.Count == 0)
                {
                    Stop();
                    ReplayFinished?.Invoke();
                    break;
                }
            }
        }

#endregion

#region Private Methods

        private static NetworkMessageReplayer FindOrCreateInstance()
        {
            if (_instance != null)
            {
                return _instance;
            }

            _instance = FindObjectOfType<NetworkMessageReplayer>();
            if (_instance != null)
            {
                return _instance;
            }

            _instance = new GameObject("Network Replayer").AddComponent<NetworkMessageReplayer>();

            return _instance;
        }

        private static MethodInfo GetOnMessageReceivedMethod() => typeof(DbConnection).GetMethod("OnMessageReceived", BindingFlags.NonPublic | BindingFlags.Instance);

        private static bool IsLocalPlayerRow(IStructuralReadWrite databaseRow) => databaseRow is MobileEntityState mobileEntityState && mobileEntityState.EntityId == Player.LocalEntityId;

        private static void InsertTableStates(DbConnection dbConnection, IEnumerable<NetworkMessageRecording.TableState> tableStates)
        {
            // var clientDBField = typeof(DbConnection).GetField("clientDB", BindingFlags.NonPublic | BindingFlags.Instance);
            // var getTableMethod = typeof(ClientCache).GetMethod("GetTable", BindingFlags.NonPublic | BindingFlags.Instance);
            // var clientDBFieldInstance = clientDBField.GetValue(dbConnection);
            // var databaseRowsByTable = new Dictionary<IRemoteTableHandle, IStructuralReadWrite[]>();
            //
            // // Apply all of the state
            // foreach (var tableState in tableStates)
            // {
            //     var table = (IRemoteTableHandle?)getTableMethod.Invoke(clientDBFieldInstance, new object[] { tableState.Name });
            //     if (table == null)
            //     {
            //         continue;
            //     }
            //
            //     var decodeValueMethod = typeof(IRemoteTableHandle).GetMethod("DecodeValue", BindingFlags.NonPublic | BindingFlags.Instance);
            //     var insertEntryMethod = typeof(IRemoteTableHandle).GetMethod("InsertEntry", BindingFlags.NonPublic | BindingFlags.Instance);
            //     var databaseRows = new IStructuralReadWrite[tableState.Rows.Length];
            //
            //     for (var i = 0; i < tableState.Rows.Length; i++)
            //     {
            //         var rowBytes = tableState.Rows[i].Bytes;
            //         var databaseRow = decodeValueMethod.Invoke(table, new object[] { rowBytes }) as IStructuralReadWrite;
            //
            //         if ((bool)insertEntryMethod.Invoke(table, new object[] { rowBytes, databaseRow }))
            //         {
            //             table.InternalInvokeValueInserted(databaseRow);
            //         }
            //
            //         databaseRows[i] = databaseRow;
            //     }
            //
            //     databaseRowsByTable.Add(table, databaseRows);
            // }
            //
            // var eventContext = new EventContext(dbConnection, new Event<Reducer>.SubscribeApplied());
            //
            // // Send out events
            // foreach (var (table, databaseRows) in databaseRowsByTable)
            // {
            //     var invokeInsertMethod = typeof(IRemoteTableHandle).GetMethod("InvokeInsert", BindingFlags.NonPublic | BindingFlags.Instance);
            //
            //     foreach (var databaseRow in databaseRows)
            //     {
            //         invokeInsertMethod.Invoke(table, new object[] { eventContext, databaseRow });
            //     }
            // }
            Debug.LogWarning("NetworkMessageReplayer.InsertTableStates called, but this method's implementation has been removed due to use of deprecated SpacetimeDB API.");
        }

#endregion

#region Public Methods

        public void Replay(NetworkMessageRecording networkMessageRecording)
        {
            _startTime = Time.timeAsDouble;
            _elapsedTimeAtPause = 0;
            _totalMessages = networkMessageRecording.NetworkMessages.Length;
            _networkMessages.Clear();

            foreach (var message in networkMessageRecording.NetworkMessages)
            {
                _networkMessages.Enqueue(message);
            }

            SpacetimeService.ClearTables(SpacetimeService.conn, x => !IsLocalPlayerRow(x));
            InsertTableStates(SpacetimeService.conn, networkMessageRecording.TableStates);
            PlayerAnimator.UseDeltaTime = true;
        }

        public void Pause()
        {
            _elapsedTimeAtPause = Time.timeAsDouble - _startTime + _elapsedTimeAtPause;
            _startTime = 0;
        }

        public void Resume()
        {
            _startTime = Time.timeAsDouble;
        }

        public void Stop()
        {
            _startTime = 0;

            PlayerAnimator.UseDeltaTime = false;
        }
        
#endregion
    }
}
#endif