using BitCraft;
using BitCraft.Spacetime;
using SpacetimeDB;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using SpacetimeDB.BSATN;
using UnityEngine;

public static class SpacetimeService
{
    public static string AuthToken { get; set; }

    #region Region
    public static DbConnection conn { get; private set; }

    public static Identity Identity { get; private set; }

    public static string RegionModuleName { get; private set; }

    // Setup and teardown callbacks exclude transient reconnects.
    public static Action<DbConnection, Exception> OnDisconnect;
    public static Action<DbConnection, Identity, string> OnConnect;
    public static Action<Exception> OnConnectError;
    public static Action<string, Exception, NextReconnect> OnReconnecting;

    public static void Connect(string host, string dbName)
    {
        if (conn != null && (conn.IsActive || conn.IsReconnecting))
        {
            Debug.LogError("A connection is aleady established");
            return;
        }

        var builder = DbConnection.Builder()
            .WithUri(host)
            .WithToken(AuthToken)
            .WithAutomaticReconnect(new AutomaticReconnectOptions
            {
                MinDelay = TimeSpan.FromSeconds(1),
                MaxDelay = TimeSpan.FromSeconds(5)
            })
            .WithDatabaseName(dbName)
            .OnConnect((connection, identity, authToken) =>
            {
                OnConnect?.Invoke(connection, identity, authToken);
            })
            .OnAutomaticReconnect((_, _, _) => Debug.Log($"Reconnected to {dbName}; waiting for subscription replay."))
            .OnConnectError((error, next) => OnConnectErrorInternal(dbName, error, next))
            .OnDisconnect(OnDisconnectInternal)
            .WithConfirmedReads(false);

        conn = builder.Build();
        RegionModuleName = dbName;
    }

    public static void Disconnect()
    {
        if (conn == null)
        {
            return;
        }

        conn.Disconnect();
        MainSceneController.Shared.SpacetimeDBNetworkManager.RemoveConnection(conn);
    }

    public static void ClearConnection()
    {
        if (conn != null)
        {
            ClearPendingMessages(conn);
            ClearTables(conn);
            //Don't set conn to null - despawning GameObjects may try to unsubscribe from it
        }
    }

    static void OnDisconnectInternal(DbConnection connection, Exception error, NextReconnect? next)
    {
        if (next.HasValue)
        {
            OnReconnecting?.Invoke(RegionModuleName, error, next.Value);
            return;
        }
        OnDisconnect?.Invoke(connection, error);
    }

    static void OnConnectErrorInternal(string module, Exception error, NextReconnect? next)
    {
        if (next.HasValue)
        {
            OnReconnecting?.Invoke(module, error, next.Value);
            return;
        }
        OnConnectError?.Invoke(error);
    }

    public static void ClearTables(DbConnection regionConnection, Func<IStructuralReadWrite, bool> deleteFilter = null)
    {
        var tableFields = typeof(RemoteTables).GetFields();
        var tables = tableFields.Select(fi => fi.GetValue(regionConnection.Db) as IRemoteTableHandle).ToList();
        var eventContext = new EventContext(regionConnection, new Event<Reducer>.SubscribeApplied());

        ClearTables(tables, eventContext, deleteFilter);
    }
    #endregion



    #region Global
    public static BitCraft.Global.DbConnection global { get; private set; }

    public static Action<BitCraft.Global.DbConnection, Identity, string> OnGlobalConnect;
    public static Action<BitCraft.Global.DbConnection, Exception> OnGlobalDisconnect;

    public static string GlobalHost, GlobalModule;

    public static void GlobalConnect(string host, string dbName)
    {
        if (global != null && (global.IsActive || global.IsReconnecting))
        {
            Debug.LogError("A connection is aleady established");
            return;
        }

        (GlobalHost, GlobalModule) = (host, dbName);
        var builder = BitCraft.Global.DbConnection.Builder()
            .WithUri(host)
            .WithToken(AuthToken)
            .WithAutomaticReconnect(new AutomaticReconnectOptions
            {
                MinDelay = TimeSpan.FromSeconds(1),
                MaxDelay = TimeSpan.FromSeconds(5)
            })
            .WithDatabaseName(dbName)
            .OnConnect((dbConnection, identity, authToken) =>
            {
                Identity = identity;
                OnGlobalConnect?.Invoke(dbConnection, identity, authToken);
            })
            .OnAutomaticReconnect((_, _, _) => Debug.Log($"Reconnected to {dbName}; waiting for subscription replay."))
            .OnConnectError((error, next) => OnConnectErrorInternal(dbName, error, next))
            .OnDisconnect(OnGlobalDisconnectInternal)
            .WithConfirmedReads(false);

        global = builder.Build();
    }

    static void OnGlobalDisconnectInternal(BitCraft.Global.DbConnection conn, Exception e, NextReconnect? next)
    {
        if (next.HasValue)
        {
            OnReconnecting?.Invoke(GlobalModule, e, next.Value);
            return;
        }
        OnGlobalDisconnect?.Invoke(conn, e);
    }

    public static void GlobalDisconnect()
    {
        if (global == null)
        {
            return;
        }

        global.Disconnect();
        MainSceneController.Shared.SpacetimeDBNetworkManager.RemoveConnection(global);
    }

    public static void ClearGlobalConnection()
    {
        if (global != null)
        {
            ClearTables(global);
            //Don't set global to null - despawning GameObjects may try to unsubscribe from it
        }
    }

    public static void ClearTables(BitCraft.Global.DbConnection globalConnection, Func<IStructuralReadWrite, bool> deleteFilter = null)
    {
        var tableFields = typeof(BitCraft.Global.RemoteTables).GetFields();
        var tables = tableFields.Select(fi => fi.GetValue(globalConnection.Db) as IRemoteTableHandle).ToList();
        var eventContext = new BitCraft.Global.EventContext(globalConnection, new Event<BitCraft.Global.Reducer>.SubscribeApplied());

        ClearTables(tables, eventContext, deleteFilter);
    }
    #endregion



    #region Util
    public static void DisconnectAndClearAll()
    {
        Disconnect();
        GlobalDisconnect();
        ClearConnection();
        ClearGlobalConnection();
    }

    public static void DeallocateConnections()
    {
        conn = null;
        global = null;
    }

    private static void ClearTables(List<IRemoteTableHandle> tables, IEventContext eventContext, Func<IStructuralReadWrite, bool> deleteFilter)
    {
        var entriesByTable = new Dictionary<IRemoteTableHandle, List<IStructuralReadWrite>>();

        var emptyArgs = Array.Empty<object>();
        foreach (var table in tables)
        {
            var iterEntriesMethod = table.GetType().GetMethod("Iter", BindingFlags.Public | BindingFlags.Instance);
            var entries = iterEntriesMethod.Invoke(table, emptyArgs) as IEnumerable<IStructuralReadWrite>;
            if (deleteFilter != null)
            {
                entries = entries.Where(deleteFilter);
            }

            entriesByTable.Add(table, entries.ToList());
        }

        // First trigger OnBeforeDelete
        var args2 = new object[] { eventContext, null };
        foreach (var (table, entries) in entriesByTable)
        {
            var invokeBeforeDeleteMethod = table.GetType().BaseType.GetMethod("InvokeBeforeDelete", BindingFlags.NonPublic | BindingFlags.Instance);

            foreach (var entry in entries)
            {
                try
                {
                    args2[1] = entry;
                    invokeBeforeDeleteMethod.Invoke(table, args2);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }

        // Apply all of the state
        var args1 = new object[1];
        foreach (var (table, entries) in entriesByTable)
        {
            var tableBaseType = GetTableHandleBaseType(table.GetType());
            var internalDelete = tableBaseType.GetField("<OnInternalDeleteHandler>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly).GetValue(table);
            var internalDeleteInvoke = internalDelete.GetType().GetMethod("Invoke", BindingFlags.Public | BindingFlags.Instance);
            var entriesField = tableBaseType.GetField("Entries", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly).GetValue(table);
            var entriesDict = entriesField.GetType().GetField("RawDict", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(entriesField) as IDictionary;
            entriesDict.Clear();

            foreach (var entry in entries)
            {
                args1[0] = entry;
                internalDeleteInvoke.Invoke(internalDelete, args1);
            }
        }

        // Send out events
        foreach (var (table, entries) in entriesByTable)
        {
            var invokeDeleteMethod = table.GetType().BaseType.GetMethod("InvokeDelete", BindingFlags.NonPublic | BindingFlags.Instance);

            foreach (var entry in entries)
            {
                try
                {
                    args2[1] = entry;
                    invokeDeleteMethod.Invoke(table, args2);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }
    }

    private static Type GetTableHandleBaseType(Type tableType)
    {
        while (tableType != null)
        {
            if (tableType.GetField("Entries", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly) != null)
            {
                return tableType;
            }

            tableType = tableType.BaseType;
        }

        throw new InvalidOperationException("Unable to find the SpacetimeDB table cache.");
    }

    public static void ClearPendingMessages(DbConnection dbConnection)
    {
        var fi = typeof(DbConnection).BaseType.GetField("_applyQueue", BindingFlags.NonPublic | BindingFlags.Instance);
        var concurrentCollection = fi.GetValue(dbConnection) as ICollection;
        var miTake = concurrentCollection.GetType().GetMethod("Take", Type.EmptyTypes);
        object[] par = new object[0];
        for (int i = 0; i < concurrentCollection.Count; i++)
        {
            miTake.Invoke(concurrentCollection, par);
        }
    }

    public static string ToQueryString(this Identity identity)
    {
        var identityString = identity.ToString().ToLower();

        if (identityString.StartsWith('x'))
        {
            return "0" + identityString;
        }

        if (!identityString.StartsWith("0x"))
        {
            return "0x" + identityString;
        }

        return identityString;
    }

    public static class SpacetimeCallbackManipulator
    {
        struct TableCallbacks
        {
            public Delegate Insert;
            public Delegate Update;
            public Delegate Delete;
            public Delegate BeforeDelete;
        }

        private static Dictionary<string, TableCallbacks> Tables;
        private static Dictionary<string, Delegate> Reducers;

        public static void StoreCallbacks(DbConnection conn)
        {
            if (Tables == null)
            {
                Tables = new Dictionary<string, TableCallbacks>(300);
                Reducers = new Dictionary<string, Delegate>(128);
            }

            Tables.Clear();

            var db = conn.Db;
            foreach (var fi in db.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                var table = fi.GetValue(db);
                var tableType = table.GetType();
                if (!tableType.BaseType.IsGenericType || tableType.BaseType.GetGenericTypeDefinition() != typeof(RemoteTableHandle<,>)) { continue; }

                var fields = tableType.BaseType.GetFields(BindingFlags.NonPublic | BindingFlags.Instance);
                TableCallbacks cb = default;
                cb.Insert = (Delegate)fields.Where(f => f.Name == "OnInsert").First().GetValue(table);
                cb.Update = (Delegate)fields.Where(f => f.Name == "OnUpdate").First().GetValue(table);
                cb.Delete = (Delegate)fields.Where(f => f.Name == "OnDelete").First().GetValue(table);
                cb.BeforeDelete = (Delegate)fields.Where(f => f.Name == "OnBeforeDelete").First().GetValue(table);
                Tables.Add(fi.Name, cb);
            }

            foreach (var fi in conn.Reducers.GetType().GetFields(BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (!fi.Name.StartsWith("On") || !fi.FieldType.IsSubclassOf(typeof(Delegate))) { continue; }

                Reducers.Add(fi.Name, (Delegate)fi.GetValue(conn.Reducers));
            }
        }

        public static void RestoreCallbacks(DbConnection conn)
        {
            if (Tables == null)
            {
                return;
            }

            var db = conn.Db;
            var dbType = db.GetType();
            foreach (var (name, cb) in Tables)
            {
                var table = dbType.GetField(name).GetValue(db);
                var tableType = table.GetType().BaseType;
                tableType.GetField("OnInsert", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(table, cb.Insert);
                tableType.GetField("OnUpdate", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(table, cb.Update);
                tableType.GetField("OnDelete", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(table, cb.Delete);
                tableType.GetField("OnBeforeDelete", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(table, cb.BeforeDelete);
            }

            var reducerType = conn.Reducers.GetType();
            foreach (var (name, cb) in Reducers)
            {
                reducerType.GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(conn.Reducers, cb);
            }
        }
    }

    public static bool IsTriggeredByMyIdentity(EventContext eventContext) => eventContext.Event is Event<Reducer>.Reducer reducer && reducer.ReducerEvent.CallerIdentity == Identity;

    #endregion
}