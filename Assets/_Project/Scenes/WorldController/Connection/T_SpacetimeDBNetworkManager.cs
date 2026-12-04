using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using BitCraft.Spacetime;
using SpacetimeDB;
using UnityEngine;
using IDbConnection = SpacetimeDB.IDbConnection;

namespace BitCraft
{
    public class T_SpacetimeDBNetworkManager
    {
        private ConcurrentDictionary<int, LoginManager> _activeConnections = new();
        public ConcurrentDictionary<int, LoginManager> RegionConnections = new();

        public bool AddConnection(int id, LoginManager conn)
        {
            Debug.Log($"adding connection {id}");
            if (id > 0)
            {
                RegionConnections.TryAdd(id, conn);
            }
            return _activeConnections.TryAdd(id, conn);
        }

        public bool RemoveConnection(int id)
        {
            return _activeConnections.TryRemove(id, out _) &&
                   RegionConnections.TryRemove(id, out _);
        }

        private void ForEachConnection(Action<IDbConnection> action)
        {
            foreach (var loginManager in _activeConnections.Values.ToArray())
            {
                action(loginManager.Connection);
            }
        }

        public void Update() => ForEachConnection(conn => conn.FrameTick());

        public void DisconnectAll()
        {
            ForEachConnection(conn =>
            {
                try { conn.Disconnect(); } catch { }
            });
            _activeConnections.Clear();
            RegionConnections.Clear();
        }

        public bool TryGetRegionConnection(int regionId, out LoginManager connMan)
        {
            return RegionConnections.TryGetValue(regionId, out connMan);
        }

        public bool IsTriggeredByMyIdentity(EventContext eventContext) =>
            eventContext.Event is Event<Reducer>.Reducer reducer &&
            _activeConnections.Values.Any(a => reducer.ReducerEvent.CallerIdentity == a.Identity);

        public bool IsTriggeredByMyIdentity(Identity? identity) =>
            _activeConnections.Values.Any(a => identity == a.Identity);

        public string GetAllIdentities()
        {
            return string.Join(", ", _activeConnections.Values.Select(a => a.Identity.ToString()));
        }
    }
}