using System;
using System.Threading;
using System.Threading.Tasks;
using BitCraft.Spacetime;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft
{
    public class LoginManager
    {
        private readonly string _server;
        private readonly string _module;
        private readonly T_SpacetimeDBNetworkManager _spacetimeDbNetworkManager;
        public IDbConnection Connection;

        public TimeSpan ConnectTimeout { get; set; } = TimeSpan.FromSeconds(10);

        public Identity Identity { get; private set; }

        public LoginManager(string server, string module, T_SpacetimeDBNetworkManager spacetimeDbNetworkManager)
        {
            _server = server;
            _module = module;
            _spacetimeDbNetworkManager = spacetimeDbNetworkManager;
        }

        public async Task<(Global.DbConnection, Identity, string)> ConnectGlobal(string token = "")
        {
            var taskCompletionSource = new TaskCompletionSource<(Identity identity, string authToken)>();

            var builder = Global.DbConnection.Builder()
                .WithUri(_server)
                .WithDatabaseName(_module)
                .OnConnect((conn, identity1, authToken1) =>
                {
                    Log.Info($"Connected as {identity1}");
                    taskCompletionSource.TrySetResult((identity1, authToken1));
                })
                .OnConnectError(ex =>
                {
                    Debug.LogError($"OnConnectError: {ex}");
                    taskCompletionSource.TrySetException(ex ?? new Exception("Unknown connect error"));
                })
                .OnDisconnect((conn, ex) =>
                {
                    Debug.Log($"OnDisconnect: {ex}");
                    // If we disconnect before connect completes, treat it as failure
                    taskCompletionSource.TrySetException(ex ?? new Exception("Disconnected before connect completed"));
                });

            if (!string.IsNullOrEmpty(token))
            {
                builder = builder.WithToken(token);
            }

            var dbConnection = builder.Build();
            Connection = dbConnection;
            _spacetimeDbNetworkManager.AddConnection(0, this);

            var (identity, authToken) = await taskCompletionSource.Task;

            Identity = identity;

            // Timeout guard
            if (!string.IsNullOrEmpty(authToken))
            {
                return new ValueTuple<Global.DbConnection, Identity, string>(dbConnection, identity, authToken);
            }

            _spacetimeDbNetworkManager.RemoveConnection(0);
            try { dbConnection.Disconnect(); } catch { /* ignore */ }
            return default;
        }

        public async Task<(DbConnection, Identity, string)> Connect(int regionId, string token = "")
        {
            var taskCompletionSource = new TaskCompletionSource<(Identity identity, string authToken)>();

            var builder = DbConnection.Builder()
                                .WithUri(_server)
                                .WithDatabaseName(_module)
                                .OnConnect((conn, identity1, authToken1) =>
                                {
                                    Log.Info($"Connected as {identity1}");
                                    taskCompletionSource.TrySetResult((identity1, authToken1));
                                })
                                .OnConnectError(ex =>
                                {
                                    Debug.LogError($"OnConnectError: {ex}");
                                    taskCompletionSource.TrySetException(ex ?? new Exception("Unknown connect error"));
                                })
                                .OnDisconnect((conn, ex) =>
                                {
                                    Debug.Log($"OnDisconnect: {ex}");
                                    // If we disconnect before connect completes, treat it as failure
                                    taskCompletionSource.TrySetException(ex ?? new Exception("Disconnected before connect completed"));
                                });

            if (!string.IsNullOrEmpty(token))
            {
                builder = builder.WithToken(token);
            }

            var dbConnection = builder.Build();
            Connection = dbConnection;
            _spacetimeDbNetworkManager.AddConnection(regionId, this);

            var (identity, authToken) = await taskCompletionSource.Task;

            Identity = identity;

            // Timeout guard
            if (!string.IsNullOrEmpty(authToken))
            {
                return new ValueTuple<DbConnection, Identity, string>(dbConnection, identity, authToken);
            }

            _spacetimeDbNetworkManager.RemoveConnection(regionId);
            try { dbConnection.Disconnect(); } catch { /* ignore */ }
            return default;
        }

    }
}