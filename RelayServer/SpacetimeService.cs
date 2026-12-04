using Prometheus;
using SpacetimeDB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Region = BitCraft.Spacetime;

namespace BitCraft
{
    //Connection logic:
    //  1) Connect to global module using CLI args
    //  2) Subscribe to `region_connection_info` on global module
    //  3) Combine `region_connection_info` with URL from CLI args and connect to all regions
    //Disconnects trigger reconnect. If connection can't be established after KILL_PROCESS_TIMEOUT_SEC, the process is termninated.
    //
    //Tick loop:
    //  - Tick all connections, collect newly-inserted messages
    //  - Sort new messages - OnInsert callbacks do not guarantee order of operation
    //  - Send messages in chronological order (call reducers)
    //  - Reducer responses are received during connection tick and response is immediately passed on to sender
    //
    //Note: We keep a list of sent messages until we receive reducer callbacks. If destination module is not connected, we accumulate messages and send them on reconnect.
    //Note: If a module disconnects after it processes a message but before relay receives an ack, the message will be sent and processed again on reconnect.
    //        That's OK - we have module logic to avoid processing the same message more than once.
    //        Same applies for other race conditions - combination of reconnects and module checks make IMMs very resilient
    static class SpacetimeService
	{
        const string MESSAGE_TABLE_NAME = "inter_module_message_v5";

        const int KILL_PROCESS_TIMEOUT_SEC = 5 * 60; //If we can't connect / get subscriptions after this time, kill process and let it restart
        private static readonly int[] ReconnectBackoffDelaySec = [5, 10, 30];

		class ConnectionInfo
		{
			public IDbConnection Connection;
			public List<(byte sender, (Region.InterModuleMessageV5 msg, IDisposable timer))> OutstandingMessages = new List<(byte, (Region.InterModuleMessageV5 msg, IDisposable timer))>();
			public Action<byte, Region.InterModuleMessageV5> ProcessMessageReducer;
			public Action<ulong, string> OnMessageProcessedReducer;
			public byte Id;
			public string Host, Module;
			public bool IsGlobal;
            public bool IsConnected;
            public Task ReconnectDelayTask;
            public int ReconnectAttempts;
            public DateTime? TimeoutTimestamp;
		}

		private static Dictionary<byte, ConnectionInfo> Connections = new Dictionary<byte, ConnectionInfo>(16);
		private static List<ConfigModuleInfo> NewRegionModules = new List<ConfigModuleInfo>();
        private static List<(byte sender, Region.InterModuleMessageV5 msg, IDisposable timer)> NewMessages = new List<(byte sender, Region.InterModuleMessageV5 msg, IDisposable timer)>();
        public static NLog.Logger Log => NLog.LogManager.GetLogger(nameof(SpacetimeService));

        private static object LockObject = new object();



        public static void Init()
		{
            if (Config.Data.MessageDelay > 0)
            {
                Log.Warn($"All messages will be delayed by {Config.Data.MessageDelay} ms");
            }

			InitConnection(Config.Data.GlobalModule, true);

			Task.Run(ConnectionTicker);
			Task.Run(ConnectionWatchdog);

            Metrics.OnBeforeSubmitMetrics += Metrics_OnBeforeSubmitMetrics;
		}

        private static void InitConnection(ConfigModuleInfo cfg, bool isGlobal)
		{
			var info = new ConnectionInfo()
			{
				Id = cfg.Id,
				Host = cfg.Host,
				Module = cfg.Module,
				IsGlobal = isGlobal,
			};
			Connections.Add(cfg.Id, info);
			Connect(info);
		}

		private static void Connect(ConnectionInfo info)
		{
            Log.Info($"Connecting to module {info.Id}");
			info.Connection = null;
			info.ProcessMessageReducer = null;
			info.OnMessageProcessedReducer = null;
            info.TimeoutTimestamp ??= DateTime.Now.Add(TimeSpan.FromSeconds(KILL_PROCESS_TIMEOUT_SEC));
            string token = string.IsNullOrWhiteSpace(Config.Data.AuthToken) ? null : Config.Data.AuthToken;
            try
            {
                if (info.IsGlobal)
                {
                    var conn = Global.DbConnection.Builder()
                        .WithUri(info.Host)
                        .WithDatabaseName(info.Module)
                        .WithToken(token)
                        .OnConnect(OnConnectInternal)
                        .OnConnectError(e => OnConnectErrorInternal(info, e))
                        .OnDisconnect(OnDisconnectInternal)
                        .Build();
                    info.Connection = conn;
                    info.ProcessMessageReducer = (from, msg) => conn.Reducers.ProcessInterModuleMessage(from, TypeConverter<Region.InterModuleMessageV5, Global.InterModuleMessageV5>.Convert(msg));
                    info.OnMessageProcessedReducer = conn.Reducers.OnInterModuleMessageProcessed;
                }
                else
                {
                    var conn = Region.DbConnection.Builder()
                        .WithUri(info.Host)
                        .WithDatabaseName(info.Module)
                        .WithToken(token)
                        .OnConnect(OnConnectInternal)
                        .OnConnectError(e => OnConnectErrorInternal(info, e))
                        .OnDisconnect(OnDisconnectInternal)
                        .Build();
                    info.Connection = conn;
                    info.ProcessMessageReducer = conn.Reducers.ProcessInterModuleMessage;
                    info.OnMessageProcessedReducer = conn.Reducers.OnInterModuleMessageProcessed;
                }
            }
            catch (OutOfMemoryException)
            {
                //We can't recover from running out of memory, but if we kill process it should get restarted by K8s
                Environment.Exit(0xff);
                return;
            }
            Metrics.ModuleConnectAttempts.WithLabels(info.Id.ToString()).Inc();
        }

		private static async Task ConnectionTicker()
		{
			while (true)
			{
				await Task.Delay(10);
                lock (LockObject)
                {
                    foreach (var conn in Connections.Values)
                    {
                        if (conn.Connection == null)
                        {
                            continue;
                        }

                        try
                        {
                            conn.Connection.FrameTick();
                        }
                        catch (Exception e)
                        {
                            Log.Error(e);
                        }
                    }

                    NewMessages.Sort((a, b) => (int)a.Item2.Id - (int)b.Item2.Id); //Make sure messages are sent in the right order
                    if (Config.Data.MessageDelay > 0)
                    {
                        var msg = NewMessages.ToArray();
                        _ = Task.Run(async () =>
                        {
                            await Task.Delay(Config.Data.MessageDelay);
                            lock (LockObject)
                            {
                                foreach (var (sender, msg, timer) in msg)
                                {
                                    SendMessage(sender, msg.To, msg, timer);
                                }
                            }
                        });
                    }
                    else
                    {
                        foreach (var (sender, msg, timer) in NewMessages)
                        {
                            SendMessage(sender, msg.To, msg, timer);
                        }
                    }
                    NewMessages.Clear();

                    foreach (var n in NewRegionModules)
                    {
                        InitConnection(n, false);
                    }
                    NewRegionModules.Clear();
                }
            }
		}

		private static void OnDisconnectInternal(IDbConnection conn, Exception e)
		{
			var info = GetConnectionInfo(conn);
            info.IsConnected = false;
            info.ReconnectAttempts = 0;
			Log.Error($"Module {info.Id} disconnected. Error: {e}");
			Connect(info);
			//Note: Reconnecting may re-insert already-queued messages. This is OK as modules guarantee that same messages won't be processed twice
		}

		private static void OnConnectErrorInternal(ConnectionInfo info, Exception e)
		{
			Log.Error($"Module {info.Id} encountered connection error: {e}");
            lock (info)
            {
                var delay = ReconnectBackoffDelaySec[Math.Min(info.ReconnectAttempts, ReconnectBackoffDelaySec.Length - 1)];
                info.ReconnectAttempts++;
                if (info.ReconnectDelayTask == null)
                {
                    Log.Info($"Module {info.Id} will reconnect after {delay} seconds (attempt {info.ReconnectAttempts + 1})");
                    info.ReconnectDelayTask = Task.Run(async () =>
                    {
                        await Task.Delay(delay * 1000);
                        info.ReconnectDelayTask = null;
                        Connect(info);
                    });
                }
            }
		}

		private static void OnConnectInternal(Region.DbConnection conn, Identity identity, string authToken)
		{
            Log.Info($"Connected to region module {GetConnectionId(conn)} as {identity}. Subscribing to outbox...");
            GetConnectionInfo(conn).TimeoutTimestamp = DateTime.Now.Add(TimeSpan.FromSeconds(KILL_PROCESS_TIMEOUT_SEC));
            conn.Db.InterModuleMessageV5.OnInsert += (a1, a2) => InterModuleMessageV5_OnInsert(conn, a1, a2);
			conn.Reducers.OnProcessInterModuleMessage += (p1, p2, p3) => OnMessageProcessed(conn, p1, p2, p3);
			conn.SubscriptionBuilder()
				.OnApplied(_ => OnSubscriptionApplied(conn))
				.OnError((_, e) => OnSubscriptionError(conn, e))
                .Subscribe(new string[] { $"SELECT * FROM {MESSAGE_TABLE_NAME}" });
			SendQueuedMessages(conn);

            var info = GetConnectionInfo(conn);
            info.IsConnected = true;
            info.TimeoutTimestamp = DateTime.Now.Add(TimeSpan.FromSeconds(KILL_PROCESS_TIMEOUT_SEC));
        }

		private static void OnConnectInternal(Global.DbConnection conn, Identity identity, string authToken)
		{
            Log.Info($"Connected to global module {GetConnectionId(conn)} as {identity}. Subscribing to outbox...");
            conn.Db.InterModuleMessageV5.OnInsert += (a1, a2) => InterModuleMessageV5_OnInsert(conn, a1, a2);
			conn.Db.RegionConnectionInfo.OnInsert += RegionConnectionInfo_OnInsert;
			conn.Reducers.OnProcessInterModuleMessage += (p1, p2, p3) => OnMessageProcessed(conn, p1, p2, p3);
			conn.SubscriptionBuilder()
                .OnApplied(_ =>
                {
                    conn.SubscriptionBuilder()
                    .OnApplied(_ => OnSubscriptionApplied(conn))
                    .OnError((_, e) => OnSubscriptionError(conn, e))
                    .Subscribe(new string[] { $"SELECT * FROM {MESSAGE_TABLE_NAME}",
                        "SELECT * FROM region_connection_info" });
                })
                .OnError((_, e) => OnSubscriptionError(conn, e))
                .Subscribe(new string[] { "SELECT * FROM region_connection_info" });
            SendQueuedMessages(conn);

            var info = GetConnectionInfo(conn);
            info.IsConnected = true;
            info.TimeoutTimestamp = DateTime.Now.Add(TimeSpan.FromSeconds(KILL_PROCESS_TIMEOUT_SEC));
        }

		private static void RegionConnectionInfo_OnInsert(Global.EventContext ctx, Global.RegionConnectionInfo val)
		{
			if (!Connections.ContainsKey(val.Id))
			{
				//Connecting from a callback will cause an exception, so queue the connection up instead
				var m = new ConfigModuleInfo()
				{
					Id = val.Id,
					Host = Config.Data.GlobalModule.Host,
					Module = val.Module,
				};
				NewRegionModules.Add(m);
				Log.Info("  " + m);
			}
		}

		private static void SendQueuedMessages(IDbConnection conn)
		{
			var info = GetConnectionInfo(conn);
			foreach (var msg in info.OutstandingMessages)
			{
				info.ProcessMessageReducer(msg.Item1, msg.Item2.msg);
			}
		}

		private static void OnSubscriptionApplied(IDbConnection conn)
		{
			Log.Info($"Module {GetConnectionId(conn)} subscription applied");
            GetConnectionInfo(conn).TimeoutTimestamp = null;
		}

		private static void OnSubscriptionError(IDbConnection conn, Exception e)
		{
			Log.Error($"Module {GetConnectionId(conn)} subscription error: {e}");
		}



		private static void InterModuleMessageV5_OnInsert(Region.DbConnection conn, Region.EventContext arg1, Region.InterModuleMessageV5 arg2)
		{
			var sender = GetConnectionId(conn);
			Log.Info($"Region {sender} message {arg2.Id} inserted (dst module {arg2.To})");
            var timer = Metrics.MessageProcessingTime.WithLabels([arg2.To.ToString(), arg2.Contents.GetType().Name]).NewTimer();
            NewMessages.Add((sender, arg2, timer));
            Metrics.MessageCount.WithLabels(arg2.Contents.GetType().Name).Inc();
        }

		private static void InterModuleMessageV5_OnInsert(Global.DbConnection conn, Global.EventContext arg1, Global.InterModuleMessageV5 arg2)
		{
			Log.Info($"Global message {arg2.Id} inserted (dst module {arg2.To})");
			var msg = TypeConverter<Global.InterModuleMessageV5, Region.InterModuleMessageV5>.Convert(arg2);
			var sender = GetConnectionId(conn);
            var timer = Metrics.MessageProcessingTime.WithLabels([msg.To.ToString(), msg.Contents.GetType().Name]).NewTimer();
            NewMessages.Add((sender, msg, timer));
            Metrics.MessageCount.WithLabels(arg2.Contents.GetType().Name).Inc();
        }

		private static void SendMessage(byte senderId, byte destinationId, Region.InterModuleMessageV5 msg, IDisposable metricsTimer)
		{
			if (senderId == destinationId)
			{
				throw new Exception($"Module {senderId} tried to send message to itself");
			}
			var dst = Connections[destinationId];
			dst.OutstandingMessages.Add((senderId, (msg, metricsTimer)));
            if (dst.IsConnected)
            {
                dst?.ProcessMessageReducer(senderId, msg);
                Log.Info($"[{senderId} -> {destinationId}] message {msg.Id} sent");
            }
        }

		private static void OnMessageProcessed(IDbConnection conn, Region.ReducerEventContext ctx, byte from, Region.InterModuleMessageV5 message)
		{
			string error = (ctx.Event.Status as Status.Failed)?.Failed_;
			OnMessageProcessed(conn, error, from, message);
		}

		private static void OnMessageProcessed(IDbConnection conn, Global.ReducerEventContext ctx, byte from, Global.InterModuleMessageV5 message)
		{
			string error = (ctx.Event.Status as Status.Failed)?.Failed_;
			var msg = TypeConverter<Global.InterModuleMessageV5, Region.InterModuleMessageV5>.Convert(message);
			OnMessageProcessed(conn, error, from, msg);
		}

		private static void OnMessageProcessed(IDbConnection conn, string error, byte from, Region.InterModuleMessageV5 message)
		{
			var sender = GetConnectionInfo(conn);
            bool del = false;
            for (int i = 0; i < sender.OutstandingMessages.Count; i++)
            {
                var msg = sender.OutstandingMessages[i];
                if (msg.sender == from && msg.Item2.msg.Id == message.Id)
                {
                    msg.Item2.timer.Dispose();
                    sender.OutstandingMessages.RemoveAt(i);
                    del = true;
                    break;
                }
            }
            if (!del)
			{
				Log.Error($"Message ({from}->{message.To}, {message.Id}) is not in the queue");
			}
            if (!string.IsNullOrEmpty(error))
            {
                Log.Error($"Message ({from}->{message.To}, {message.Id}) (type {message.Contents.GetType()}) returned an error: {error}");
                Metrics.MessageErrorCount.WithLabels(message.Contents.GetType().Name).Inc();
            }
			Connections[from]?.OnMessageProcessedReducer(message.Id, error);
		}



        private static async Task ConnectionWatchdog()
        {
            //Kill process if any connections are stuck in an infinite reconnect / subscribe loop
            while (true)
            {
                await Task.Delay(10_000);
                foreach (var (id, connection) in Connections)
                {
                    if (connection?.TimeoutTimestamp != null && DateTime.Now > connection.TimeoutTimestamp.Value)
                    {
                        if (!connection.IsConnected)
                        {
                            Log.Error($"Unable to connect to module {id} after {KILL_PROCESS_TIMEOUT_SEC} seconds ({connection.ReconnectAttempts} attempts). Terminating process");
                            Environment.Exit(33);
                        }
                        else
                        {
                            Log.Error($"Unable to receive subscriptions from module {id} after {KILL_PROCESS_TIMEOUT_SEC} seconds. Terminating process");
                            Environment.Exit(34);
                        }
                        return;
                    }
                }
            }
        }



		private static byte GetConnectionId(IDbConnection conn) => Connections.Where(c => c.Value.Connection == conn).Select(c => c.Key).First();

		private static ConnectionInfo GetConnectionInfo(IDbConnection conn) => Connections.Where(c => c.Value.Connection == conn).Select(c => c.Value).First();



        private static void Metrics_OnBeforeSubmitMetrics()
        {
            lock (LockObject)
            {
                foreach (var (_, connection) in Connections)
                {
                    Metrics.OutstandingMessages.WithLabels(connection.Id.ToString()).Set(connection.OutstandingMessages.Count);
                }
            }
        }
    }
}
