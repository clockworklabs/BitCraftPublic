using System;
using UnityEngine;
using UnityEditor;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using SpacetimeDB;
using Newtonsoft.Json;
using System.IO;
using System.Linq;
using ThreadInterruptedException = System.Threading.ThreadInterruptedException;
using Unity.EditorCoroutines.Editor;
using System.Collections;
using BitCraft.WorldGeneration_4_0;

public abstract class AdminWindow : EditorWindow
{
    private static AdminWindow Instance;

    public AdminWindow()
    {
        Instance = this;
    }

    public enum AdminExpandableActions //Actions with additional parameters
    {
        None,
        BroadcastNotification,
        SetRoleForPlayer,
        GetUserEntityId,
        GetUserIdentity,
        BypassLoginQueue,
    }

    public static string GameServerUrl = "";
    public static string GameServerModule = "";
    public static string AuthToken = "";
    public static string ApiServerUrl = "";
    public static string ApiServerUsername = "";
    public static string ApiServerPassword = "";

    public static bool HasActiveQueries;

    public static AdminExpandableActions ExpandedAction;
    abstract protected AdminTab Tab { get; set; }

    private void OnGUI()
    {
        Tab.DrawHeader();
        GUILayout.Space(10);
        foreach (var a in Tab.Actions)
        {
            a.DrawHeader();
            if (a.ShouldDrawContent)
            {
                a.BeforeDrawContent();
                a.DrawContent();
                a.AfterDrawContent();
            }
        }

        GUILayout.Space(20);
        if (HasActiveQueries)
        {
            GUI.color = Color.red;
            GUILayout.Label("Running queries...");
            GUI.color = Color.white;
        }
    }

    #region Concrete Classes

    public class AdminSpacetimeWindow : AdminWindow
    {
        protected override AdminTab Tab { get; set; } = new GameServerTab();

        [MenuItem("BitCraft/Admin Spacetime Manager", priority = 2)]
        public static void OpenAdminWindow()
        {
            EditorWindow.GetWindow<AdminSpacetimeWindow>("BitCraft Admin Spacetime Manager");
        }
    }

    public class AdminApiServerWindow : AdminWindow
    {
        protected override AdminTab Tab { get; set; } = new ApiServerTab();

        [MenuItem("BitCraft/Admin Api Server Manager", priority = 2)]
        public static void OpenAdminWindow()
        {
            EditorWindow.GetWindow<AdminApiServerWindow>("BitCraft Admin Api Server Manager");
        }
    }

    #endregion


    #region Tabs
    abstract protected class AdminTab
    {
        public abstract string Name { get; }
        public abstract AdminAction[] Actions { get; }

        public virtual void DrawHeader() { }
    }

    class GameServerTab : AdminTab
    {
        public override string Name => "Game Server";
        public override AdminAction[] Actions { get; } = new AdminAction[]
            {
                new ActionBroadcastNotification(AdminExpandableActions.BroadcastNotification, "Broadcast Notification"),
                new ActionSetRoleForPlayer(AdminExpandableActions.SetRoleForPlayer, "Set User Role"),
                new ActionGetUserEntityId(AdminExpandableActions.GetUserEntityId, "Get User EntityID"),
                new ActionGetUserIdentity(AdminExpandableActions.GetUserIdentity, "Get User Identity"),
                new ActionBypassLoginQueue(AdminExpandableActions.BypassLoginQueue, "Bypass Login Queue"),
                new AdminButtonAction("Sign Everyone Out", "Are you sure you want to sign everyone out?", () => CallReducer("admin_sign_out_all")),
            };

        public override void DrawHeader()
        {
            GameServerUrl = EditorGUILayout.TextField("Host", GameServerUrl);
            GameServerModule = EditorGUILayout.TextField("Database", GameServerModule);
            AuthToken = EditorGUILayout.TextField("Token", AuthToken);
            GUI.enabled = EditorApplication.isPlaying;
            if (GUILayout.Button("Load from UserPrefs (must be in play mode)"))
            {
                AuthToken = BitCraft.UserPrefs.AuthToken;
            }
            GUI.enabled = true;
        }
    }

    class ApiServerTab : AdminTab
    {
        public override string Name => "Api Server";
        public static string TargetEmail = "";

        public override AdminAction[] Actions { get; } = new AdminAction[]
            {
                new AdminButtonAction("Block New Logins", "Are you sure you want to block new logins?", () => ApiServerPostRequest($"{ApiServerUrl.TrimEnd('/')}/api/admin/status/set-unavailable", "{}", null)),
                new AdminButtonAction("Allow New Logins", "Are you sure you want to allow new logins?", () => ApiServerPostRequest($"{ApiServerUrl.TrimEnd('/')}/api/admin/status/set-available", "{}", null)),
                new AdminButtonAction("Add to Skip Queue List by Email (Permanent)", $"Are you sure you want to add the email '{TargetEmail}' to the permanent skip queue list? If the email was previously added as One Off, this will override it to be Permanent. If the player is currently in the queue, this will be applied immediately.", () =>
                {
                     if (string.IsNullOrEmpty(TargetEmail))
                    {
                        Debug.LogError("Invalid input - TargetEmail can't be empty");
                        return;
                    }

                    ApiServerPostRequest($"{ApiServerUrl.TrimEnd('/')}/api/admin/allowList/{TargetEmail}", "{}", null);
                }),
                new AdminButtonAction("Add to Skip Queue List by Email (One off)", $"Are you sure you want to skip the queue (one off) for the email '{TargetEmail}'? If the email was previously added as Permanent, this will override it to be One Off. If the player is currently in the queue, this will be applied immediately. Otherwise, this will be applied the next time they login.", () =>
                {
                     if (string.IsNullOrEmpty(TargetEmail))
                    {
                        Debug.LogError("Invalid input - TargetEmail can't be empty");
                        return;
                    }

                    ApiServerPostRequest($"{ApiServerUrl.TrimEnd('/')}/api/admin/allowListOneOff/{TargetEmail}", "{}", null);
                }),
                new AdminButtonAction("Delete from Permanent Skip Queue List by Email (Both Permanent and One Off)", $"Are you sure you want to delete the email '{TargetEmail}' from the skip queue list? This includes both Permanent and One Off lists.", () =>
                {
                     if (string.IsNullOrEmpty(TargetEmail))
                    {
                        Debug.LogError("Invalid input - TargetEmail can't be empty");
                        return;
                    }

                    ApiServerDeleteRequest($"{ApiServerUrl.TrimEnd('/')}/api/admin/allowList/{TargetEmail}", "{}", null);
                }),
            };

        public override void DrawHeader()
        {
            ApiServerUrl = EditorGUILayout.TextField("URL", ApiServerUrl);
            ApiServerUsername = EditorGUILayout.TextField("Username", ApiServerUsername);
            ApiServerPassword = EditorGUILayout.TextField("Password", ApiServerPassword);
            TargetEmail = EditorGUILayout.TextField("Target Email", TargetEmail);
        }
    }
    #endregion



    #region Actions
    abstract protected class AdminAction
    {
        public readonly string Title;

        public virtual bool ShouldDrawContent => false;

        public AdminAction(string title)
        {
            Title = title;
        }

        public virtual void DrawHeader()
        {
        }

        public virtual void BeforeDrawContent()
        {
        }

        public virtual void DrawContent()
        {
        }

        public virtual void AfterDrawContent()
        {
        }
    }

    class AdminButtonAction : AdminAction
    {
        public readonly Action Callback;
        public readonly string ConfirmationText;

        public AdminButtonAction(string title, string confirmationText, Action callback) : base(title)
        {
            ConfirmationText = confirmationText;
            Callback = callback;
        }

        public override void DrawHeader()
        {
            if (GUILayout.Button(Title) && EditorUtility.DisplayDialog("Confirm action", ConfirmationText, "Send", "Cancel"))
            {
                Callback();
            }
        }
    }

    abstract class AdminCollapsableAction : AdminAction
    {
        public readonly AdminExpandableActions Action;

        public override bool ShouldDrawContent => ExpandedAction == Action;

        public AdminCollapsableAction(AdminExpandableActions action, string title) : base(title)
        {
            Action = action;
        }

        public override void DrawHeader()
        {
            bool prevEnabled = ShouldDrawContent;
            bool v = EditorGUILayout.Foldout(prevEnabled, Title);
            if (!prevEnabled & v)
                ExpandedAction = Action;
            else if (prevEnabled & !v)
                ExpandedAction = AdminExpandableActions.None;
        }

        public override void AfterDrawContent()
        {
            GUILayout.Space(10);
        }
    }

    class ActionBroadcastNotification : AdminCollapsableAction
    {
        public string NotificationTitle = "Server Message";
        public string NotificationText = "";

        public ActionBroadcastNotification(AdminExpandableActions action, string title) : base(action, title) { }

        public override void DrawContent()
        {
            NotificationTitle = EditorGUILayout.TextField("Title", NotificationTitle);
            EditorGUILayout.PrefixLabel("Message");
            NotificationText = EditorGUILayout.TextArea(NotificationText, GUILayout.MinHeight(60));
            if (GUILayout.Button("Send"))
            {
                if (string.IsNullOrEmpty(NotificationTitle))
                {
                    EditorUtility.DisplayDialog("Invalid input", "Title can't be empty", "OK");
                }
                else if (string.IsNullOrEmpty(NotificationText))
                {
                    EditorUtility.DisplayDialog("Invalid input", "Message can't be empty", "OK");
                }
                else if (EditorUtility.DisplayDialog("Send notification?", $"Are you sure you want to send the following notification?\r\n{NotificationTitle}\r\n{NotificationText}", "Send", "Cancel"))
                {
                    CallReducer("admin_broadcast", NotificationTitle, NotificationText);
                }
            }
        }
    }

    class ActionSetRoleForPlayer : AdminCollapsableAction
    {
        public string Identity = "";
        public BitCraft.Spacetime.Role Role = BitCraft.Spacetime.Role.Player;

        public ActionSetRoleForPlayer(AdminExpandableActions action, string title) : base(action, title) { }

        public override void DrawContent()
        {
            Identity = EditorGUILayout.TextField("Identity", Identity);
            Role = (BitCraft.Spacetime.Role)EditorGUILayout.EnumPopup("Role", Role);
            if (GUILayout.Button("Send"))
            {
                if (string.IsNullOrEmpty(Identity))
                {
                    EditorUtility.DisplayDialog("Invalid input", "Identity can't be empty", "OK");
                }
                else if (EditorUtility.DisplayDialog("Change role?", $"Are you sure you want to make {Identity} {Role}?", "Send", "Cancel"))
                {
                    CallReducer("set_role_for_identity", Identity, Role);
                }
            }
        }
    }

    class ActionGetUserEntityId : AdminCollapsableAction
    {
        public string Identity = "";
        public string Username = "";
        public string EntityId = "";

        public ActionGetUserEntityId(AdminExpandableActions action, string title) : base(action, title) { }

        public override void DrawContent()
        {
            Identity = EditorGUILayout.TextField("Identity", Identity);
            if (GUILayout.Button("Get"))
            {
                if (string.IsNullOrEmpty(Identity))
                {
                    EditorUtility.DisplayDialog("Invalid input", "Identity can't be empty", "OK");
                }
                else
                {
                    string formattedIdentity = Identity.ToLower();
                    if (formattedIdentity.StartsWith('x'))
                        formattedIdentity = "0" + formattedIdentity;
                    else if (!Identity.StartsWith("0x"))
                        formattedIdentity = "0x" + formattedIdentity;

                    EntityId = "...";
                    RunSqlQuery($"SELECT entity_id FROM UserState WHERE identity = {formattedIdentity}",
                        json =>
                        {
                            if (string.IsNullOrEmpty(json))
                            {
                                EntityId = "Error";
                                return;
                            }
                            //Lazy person's way of parsing json :D
                            var i = json.LastIndexOf("[[") + 2;
                            if (i == 1) //IndexOf == -1
                            {
                                EntityId = "User not found";
                                return;
                            }
                            var val = json.Substring(i, json.LastIndexOf("]]") - i);
                            if (val == "")
                            {
                                val = "User not found";
                            }
                            EntityId = val.Replace("],[", ", ");
                        });
                }
            }

            GUILayout.Space(10);
            Username = EditorGUILayout.TextField("Username", Username);
            if (GUILayout.Button("Get"))
            {
                if (string.IsNullOrEmpty(Username))
                {
                    EditorUtility.DisplayDialog("Invalid input", "Username can't be empty", "OK");
                }
                else
                {
                    EntityId = "...";
                    RunSqlQuery($"SELECT entity_id FROM PlayerLowercaseUsernameState WHERE username_lowercase = '{Username.ToLower()}'",
                        json =>
                        {
                            if (string.IsNullOrEmpty(json))
                            {
                                EntityId = "Error";
                                return;
                            }
                            //Lazy person's way of parsing json :D
                            var i = json.LastIndexOf("[[") + 2;
                            if (i == 1) //IndexOf == -1
                            {
                                EntityId = "User not found";
                                return;
                            }
                            var val = json.Substring(i, json.LastIndexOf("]]") - i);
                            if (val == "")
                            {
                                val = "User not found";
                            }
                            EntityId = val;
                        });
                }
            }

            GUILayout.Space(10);
            EditorGUILayout.TextField("Entity ID", EntityId);
        }
    }

    class ActionGetUserIdentity : AdminCollapsableAction
    {
        public string Username = "";
        public string EntityId = "";
        public string Identity = "";

        public ActionGetUserIdentity(AdminExpandableActions action, string title) : base(action, title) { }

        public override void DrawContent()
        {
            EntityId = EditorGUILayout.TextField("Entity ID", EntityId);
            if (GUILayout.Button("Get"))
            {
                if (string.IsNullOrEmpty(EntityId) || !ulong.TryParse(EntityId, out ulong id))
                {
                    EditorUtility.DisplayDialog("Invalid input", "Entity ID must be a number", "OK");
                }
                else
                {
                    Identity = "...";
                    RunSqlQuery($"SELECT identity FROM UserState WHERE entity_id = {EntityId}",
                        json =>
                        {
                            if (string.IsNullOrEmpty(json))
                            {
                                Identity = "Error";
                                return;
                            }
                            //Lazy person's way of parsing json :D
                            var i = json.LastIndexOf("[[") + 2;
                            if (i == 1) //IndexOf == -1
                            {
                                Identity = "User not found";
                                return;
                            }
                            var val = json.Substring(i, json.LastIndexOf("]]]") - i);
                            if (val == "")
                            {
                                val = "User not found";
                            }
                            Identity = val.Trim('"');
                        });
                }
            }

            GUILayout.Space(10);
            Username = EditorGUILayout.TextField("Username", Username);
            if (GUILayout.Button("Get"))
            {
                if (string.IsNullOrEmpty(Username))
                {
                    EditorUtility.DisplayDialog("Invalid input", "Username can't be empty", "OK");
                }
                else
                {
                    Identity = "...";
                    RunSqlQuery($"SELECT identity FROM UserState join PlayerState on PlayerState.entity_id = UserState.entity_id WHERE PlayerState.username = '{Username}'",
                        json =>
                        {
                            if (string.IsNullOrEmpty(json))
                            {
                                Identity = "Error";
                                return;
                            }
                            //Lazy person's way of parsing json :D
                            var i = json.LastIndexOf("[[") + 2;
                            if (i == 1) //IndexOf == -1
                            {
                                Identity = "User not found";
                                return;
                            }
                            var val = json.Substring(i, json.LastIndexOf("]]]") - i);
                            if (val == "")
                            {
                                val = "User not found";
                            }
                            Identity = val.Trim('"');
                        });
                }
            }

            GUILayout.Space(10);
            EditorGUILayout.TextField("Identity", Identity);
        }
    }

    class ActionBypassLoginQueue : AdminCollapsableAction
    {
        public string Identity = "";

        public ActionBypassLoginQueue(AdminExpandableActions action, string title) : base(action, title) { }

        public override void DrawContent()
        {
            Identity = EditorGUILayout.TextField("Identity", Identity);
            if (GUILayout.Button("Send"))
            {
                if (string.IsNullOrEmpty(Identity))
                {
                    EditorUtility.DisplayDialog("Invalid input", "Identity can't be empty", "OK");
                }
                else if (EditorUtility.DisplayDialog("Bypass login queue?", $"Are you sure you want to allow {Identity} to bypass login queue?", "Send", "Cancel"))
                {
                    CallReducer("skip_login_queue", Identity);
                }
            }
        }
    }
    #endregion



    #region Web stuff
    #region Types
    public abstract class StdbCall
    {
        public abstract string ErrorInfo { get; }

        public abstract void Execute();
    }

    public class ReducerCall : StdbCall
    {
        public string reducerName;
        public string jsonData;

        public override string ErrorInfo => $"reducer {reducerName} (parameters {jsonData})";

        public override void Execute()
        {
            if (string.IsNullOrEmpty(GameServerUrl))
            {
                Debug.LogError("Invalid input - Game Server Url can't be empty");
                return;
            }
            if (string.IsNullOrEmpty(GameServerModule))
            {
                Debug.LogError("Invalid input - Game Server Module can't be empty");
                return;
            }
            if (string.IsNullOrEmpty(AuthToken))
            {
                Debug.LogError("Invalid input - Auth Token can't be empty");
                return;
            }
            if (string.IsNullOrEmpty(reducerName))
            {
                Debug.LogError("Invalid input - Reducer can't be empty");
                return;
            }
            if (string.IsNullOrEmpty(jsonData))
            {
                Debug.LogError("Invalid input - Reducer Arguments can't be empty");
                return;
            }

            if (!HttpRequestUtil.CallReducer(GameServerUrl, GameServerModule, reducerName, jsonData, AuthToken))
            {
                Debug.LogError($"Error calling reducer `{reducerName}`. Check `spacetime logs` for additional details.");
            }
        }
    }

    public class SqlCall : StdbCall
    {
        public string Sql;
        public Action<string> Callback;

        public override string ErrorInfo => $"sql query {Sql}";

        public override void Execute()
        {
            if (string.IsNullOrEmpty(GameServerUrl))
            {
                Debug.LogError("Invalid input - Game Server Url can't be empty");
                return;
            }
            if (string.IsNullOrEmpty(GameServerModule))
            {
                Debug.LogError("Invalid input - Game Server Module can't be empty");
                return;
            }
            if (string.IsNullOrEmpty(AuthToken))
            {
                Debug.LogError("Invalid input - Auth Token can't be empty");
                return;
            }
            if (string.IsNullOrEmpty(Sql))
            {
                Debug.LogError("Invalid input - Sql can't be empty");
                return;
            }

            string result = HttpRequestUtil.SqlQuery(GameServerUrl, GameServerModule, Sql, AuthToken);
            if (result == null)
            {
                Debug.LogError($"Error running SQL query `{Sql}`. Check `spacetime logs` for additional details.");
                InvokeOnMainThread(() => Callback?.Invoke(null));
            }
            else
            {
                InvokeOnMainThread(() => Callback?.Invoke(result));
            }
        }
    }

    public class POSTCall : StdbCall
    {
        public string Url;
        public string Body;
        public Action<string> Callback;

        public override string ErrorInfo => $"POST call {Url}";

        public override void Execute()
        {
            if (string.IsNullOrEmpty(Url))
            {
                Debug.LogError("Invalid input - Url can't be empty");
                return;
            }
            if (string.IsNullOrEmpty(ApiServerUsername))
            {
                Debug.LogError("Invalid input - Username can't be empty");
                return;
            }
            if (string.IsNullOrEmpty(ApiServerPassword))
            {
                Debug.LogError("Invalid input - Password can't be empty");
                return;
            }

            string result = HttpRequestUtil.PostRequest(Url, Body, $"{ApiServerUsername}:{ApiServerPassword}");
            if (result == null)
            {
                Debug.LogError($"Error running POST call `{Url}`. Check `spacetime logs` for additional details.");
                InvokeOnMainThread(() => Callback?.Invoke(null));
            }
            else
            {
                InvokeOnMainThread(() => Callback?.Invoke(result));
            }
        }
    }

    public class DELETECall : StdbCall
    {
        public string Url;
        public string Body;
        public Action<string> Callback;

        public override string ErrorInfo => $"POST call {Url}";

        public override void Execute()
        {
            if (string.IsNullOrEmpty(Url))
            {
                Debug.LogError("Invalid input - Url can't be empty");
                return;
            }
            if (string.IsNullOrEmpty(ApiServerUsername))
            {
                Debug.LogError("Invalid input - Username can't be empty");
                return;
            }
            if (string.IsNullOrEmpty(ApiServerPassword))
            {
                Debug.LogError("Invalid input - Password can't be empty");
                return;
            }

            string result = HttpRequestUtil.MakeRequest(Url, Body, $"{ApiServerUsername}:{ApiServerPassword}", method: "DELETE");
            if (result == null)
            {
                Debug.LogError($"Error running POST call `{Url}`. Check `spacetime logs` for additional details.");
                InvokeOnMainThread(() => Callback?.Invoke(null));
            }
            else
            {
                InvokeOnMainThread(() => Callback?.Invoke(result));
            }
        }
    }
    #endregion

    private static Thread SendThread;
    private static BlockingCollection<StdbCall> BlockingQueue = new BlockingCollection<StdbCall>();

    private static void SendThreadLoop()
    {
        while (true)
        {
            if (!BlockingQueue.TryTake(out var value))
            {
                if (HasActiveQueries)
                {
                    HasActiveQueries = false;
                    InvokeOnMainThread(Instance.Repaint);
                }
                Thread.Sleep(100);
                continue;
            }

            HasActiveQueries = true;
            InvokeOnMainThread(Instance.Repaint);
            try
            {
                value.Execute();
            }
            catch (ThreadInterruptedException)
            {
                // We don't reset sendThreadReducer here because this can happen if our thread has been replaced.
                Debug.LogWarning($"Request execution interrupted, response will not be reported: {value.ErrorInfo}");
            }
            catch (Exception e)
            {
                Debug.LogError($"Error running `{value.ErrorInfo}`");
                if (e is System.Net.WebException we)
                {
                    try
                    {
                        var stream = we.Response.GetResponseStream();
                        var reader = new StreamReader(stream);
                        var responseFromServer = reader.ReadToEnd();
                        Debug.LogError("Error: " + responseFromServer);
                    }
                    catch (Exception e2)
                    {
                        Debug.LogError($"Failed to retrieve error: {e2.Message}\r\n{e2.StackTrace}");
                    }
                }
                else
                {
                    Debug.LogException(e);
                }
            }
        }
    }

    private static void InvokeOnMainThread(Action a)
    {
        EditorCoroutineUtility.StartCoroutine(InvokeOnMainThread_Internal(a), Instance);
    }

    private static IEnumerator InvokeOnMainThread_Internal(Action a)
    {
        yield return null;
        a?.Invoke();
    }

    public static void CallReducer(string reducerName, params object[] args)
    {
        BlockingQueue.Add(new ReducerCall
        {
            reducerName = reducerName,
            jsonData = JsonConvert.SerializeObject(args, WorldUploader.JsonSettings),
        });
        StartSendThread();
    }

    public static void RunSqlQuery(string query, Action<string> callback)
    {
        BlockingQueue.Add(new SqlCall
        {
            Sql = query,
            Callback = callback
        });
        StartSendThread();
    }

    public static void ApiServerPostRequest(string url, string body, Action<string> callback)
    {
        BlockingQueue.Add(new POSTCall
        {
            Url = url,
            Body = body,
            Callback = callback
        });
        StartSendThread();
    }

    public static void ApiServerDeleteRequest(string url, string body, Action<string> callback)
    {
        BlockingQueue.Add(new DELETECall
        {
            Url = url,
            Body = body,
            Callback = callback
        });
        StartSendThread();
    }

    private static void StartSendThread()
    {
        if (SendThread == null)
        {
            SendThread = new Thread(SendThreadLoop);
            SendThread.IsBackground = true;
            SendThread.Start();
        }
    }
    #endregion
}