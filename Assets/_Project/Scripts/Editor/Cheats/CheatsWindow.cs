using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using BitCraft.Spacetime;
using BitCraft.WorldGeneration_4_0.Buildings;
using System;
using System.Threading.Tasks;
using BitCraft.UI.Randy;
using System.Linq;

namespace BitCraft.Cheats
{
    public class CheatsWindow : EditorWindow
    {
        private Texture2D EvenTex { get; set; }
        private Texture2D OddTex { get; set; }
        private bool CustomPlayer { get; set; }
        private ulong CustomPlayerId { get; set; } = 1;
        private bool FindPlayerFoldout;
        private string FindPlayerByName = "";
        private string FindPlayerByIdentity = "";
        private bool IsSearchingForPlayer;
        private bool QuickStartFoldout;
        private bool NpcEmpireFoldout;
        private int TabIndex { get; set; }
        private List<string> CheatQueue { get; set; } = new List<string>();
        private bool Processing { get; set; } = false;
        private CheatTab[] Tabs { get; } =
        {
            new ItemsTab(),
            new CollectiblesTab(),
            new CargoTab(),
            new XPTab(),
            new WarpTab(),
            new QuestTab(),
        };

        private CheatTab Tab => Tabs[TabIndex];
        private CheatList _cheatList;

        [MenuItem("BitCraft/I'm not cheating, you're cheating")]
        private static void ShowWindow()
        {
            var window = GetWindow<CheatsWindow>();
            window.titleContent = new GUIContent("BitCraft Cheats");
            window.Show();
        }

        private void OnEnable()
        {
            var evenColor = new Color(0, 0, 0, 0.05f);
            var evenPixels = new[]
            {
                evenColor, evenColor, evenColor, evenColor
            };

            EvenTex = new Texture2D(2, 2);
            EvenTex.SetPixels(evenPixels);
            EvenTex.Apply();

            var evenStyle = new GUIStyle
            {
                normal = new GUIStyleState
                {
                    background = EvenTex
                }
            };

            var oddColor = new Color(0, 0, 0, 0.1f);
            var oddPixels = new[]
            {
                oddColor, oddColor, oddColor, oddColor
            };

            OddTex = new Texture2D(2, 2);
            OddTex.SetPixels(oddPixels);
            OddTex.Apply();

            var oddStyle = new GUIStyle
            {
                normal = new GUIStyleState
                {
                    background = OddTex
                }
            };

            foreach (var tab in Tabs)
            {
                tab.Init(evenStyle, oddStyle);
            }

            NpcEmpireEditorFields.Load();

            EditorApplication.playModeStateChanged += OnPlayModeChange;

            if (Application.isPlaying)
            {
                OnPlayModeChange(PlayModeStateChange.EnteredPlayMode);
            }
        }

        private void OnDisable()
        {
            DestroyImmediate(EvenTex);
            DestroyImmediate(OddTex);

            EditorApplication.playModeStateChanged -= OnPlayModeChange;
        }

        private void OnPlayModeChange(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode && state != PlayModeStateChange.EnteredEditMode)
            {
                return;
            }

            foreach (var tab in Tabs)
            {
                tab.OnPlayMode(state == PlayModeStateChange.EnteredPlayMode);
            }
        }

        private void OnGUI()
        {
            var playerId = CustomPlayer ? CustomPlayerId : Player.Local != null ? Player.LocalEntityId : 0;

            #region Player ID
            GUILayout.BeginHorizontal();

            GUI.enabled = CustomPlayer;
            playerId = (ulong)EditorGUILayout.LongField("Player Id:", (long)playerId);
            GUI.enabled = true;

            if (CustomPlayer)
            {
                CustomPlayerId = playerId;
            }

            CustomPlayer = !GUILayout.Toggle(!CustomPlayer, "Local Player", "Button");

            GUILayout.EndHorizontal();

            GUI.enabled = EditorApplication.isPlaying & !IsSearchingForPlayer;
            FindPlayerFoldout = EditorGUILayout.Foldout(FindPlayerFoldout, "Find Player (must be in playmode)");
            if (FindPlayerFoldout)
            {
                #region Find by username
                GUILayout.BeginHorizontal();
                GUILayout.Space(20);
                GUILayout.Label("Username", GUILayout.Width(70));
                FindPlayerByName = GUILayout.TextField(FindPlayerByName);
                if (GUILayout.Button("Find", GUILayout.Width(50)))
                {
                    IsSearchingForPlayer = true;
                    Task.Run(async () =>
                    {
                        try
                        {
                            var result = await SpacetimeService.global.Db.PlayerLowercaseUsernameState.RemoteQuery($"WHERE username_lowercase = '{FindPlayerByName.ToLower()}'").SetTimeout(5000);
                            if (!result.success)
                            {
                                EditorUtility.DisplayDialog("Error", "Request timed out", "OK");
                            }
                            else if (result.result.Length == 0)
                            {
                                EditorUtility.DisplayDialog("Error", "Player not found", "OK");
                            }
                            else
                            {
                                CustomPlayer = true;
                                CustomPlayerId = result.result[0].EntityId;
                            }
                        }
                        catch (Exception e)
                        {
                            Debug.LogError($"Failed to find player: {e}");
                            EditorUtility.DisplayDialog("Error", "See console for more info", "OK");
                        }
                        finally
                        {
                            IsSearchingForPlayer = false;
                        }
                    });
                }
                GUILayout.EndHorizontal();
                #endregion

                #region Find by identity
                GUILayout.BeginHorizontal(GUILayout.ExpandWidth(false));
                GUILayout.Space(20);
                GUILayout.Label("Identity", GUILayout.Width(70));
                FindPlayerByIdentity = GUILayout.TextField(FindPlayerByIdentity, GUILayout.Width(position.width - 150));
                if (GUILayout.Button("Find", GUILayout.Width(50)))
                {
                    IsSearchingForPlayer = true;
                    Task.Run(async () =>
                    {
                        try
                        {
                            string formattedIdentity = FindPlayerByIdentity.ToLower();
                            if (formattedIdentity.StartsWith('x'))
                                formattedIdentity = "0" + formattedIdentity;
                            else if (!FindPlayerByIdentity.StartsWith("0x"))
                                formattedIdentity = "0x" + formattedIdentity;

                            var result = await SpacetimeService.conn.Db.UserState.RemoteQuery($"WHERE identity = {formattedIdentity}").SetTimeout(5000);
                            if (!result.success)
                            {
                                EditorUtility.DisplayDialog("Error", "Request timed out", "OK");
                            }
                            else if (result.result.Length == 0)
                            {
                                EditorUtility.DisplayDialog("Error", "Player not found", "OK");
                            }
                            else
                            {
                                CustomPlayer = true;
                                CustomPlayerId = result.result[0].EntityId;
                            }
                        }
                        catch (Exception e)
                        {
                            Debug.LogError($"Failed to find player: {e}");
                            EditorUtility.DisplayDialog("Error", "See console for more info", "OK");
                        }
                        finally
                        {
                            IsSearchingForPlayer = false;
                        }
                    });
                }
                GUILayout.EndHorizontal();
                #endregion

                GUI.enabled = true;
            }
            GUI.enabled = true;
            #endregion

            EditorGUILayout.Space();

            GUILayout.BeginHorizontal();

#pragma warning disable CS0618 // EditorGUILayout.ObjectField is obsolete
            _cheatList = EditorGUILayout.ObjectField(GUIContent.none, _cheatList, typeof(CheatList)) as CheatList;
#pragma warning restore CS0618

            if (GUILayout.Button("Execute") && _cheatList != null)
            {
                _cheatList.Execute(playerId);
            }

            GUILayout.EndHorizontal();

            EditorGUILayout.Space();

#if ENABLE_BLUEPRINTS
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Create blueprint (F7)"))
            {
                GameObject.FindObjectOfType<BlueprintInputManager>()?.SetModeCreateBlueprint();
            }
            if (GUILayout.Button("Place blueprint (F8)"))
            {
                GameObject.FindObjectOfType<BlueprintInputManager>()?.SetModePlaceBlueprint();
            }
            GUILayout.EndHorizontal();
#endif

            EditorGUILayout.Separator();
            QuickStartFoldout = EditorGUILayout.Foldout(QuickStartFoldout, "Quick Start");
            if (QuickStartFoldout)
            {
                EditorToggle("Skip Landing Page", EditorPrefsKeys.QUICKSTART_SKIP_LANDDING_PAGE);
                EditorToggle("Auto Login", EditorPrefsKeys.QUICKSTART_AUTO_LOGIN);
                EditorToggle("Skip Onboarding", EditorPrefsKeys.QUICKSTART_SKIP_ONBOARDING);
                EditorToggle("GM Override (force-enable cheats)", EditorPrefsKeys.QUICKSTART_GM_OVERRIDE);
            }
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("Quick Cheats");
            //if (GUILayout.Button("100k Coins"))
            //{
            //    CheatCommands.GrantItem((ulong)playerId, ItemDesc.IdByName("Hex Coin"), 100000);
            //}
            if (GUILayout.Button("Max Skills"))
            {
                foreach (var skill in SkillDesc.Enumerator)
                {
                    CheatCommands.GrantExperience(playerId, skill.Id, 127000000);
                }
            }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Flint Tools"))
            {
                CheatCommands.GrantItem(playerId, ItemDesc.GetByName("Flint Axe").Id, 1);
                CheatCommands.GrantItem(playerId, ItemDesc.GetByName("Flint Saw").Id, 1);
                CheatCommands.GrantItem(playerId, ItemDesc.GetByName("Flint Chisel").Id, 1);
                CheatCommands.GrantItem(playerId, ItemDesc.GetByName("Flint Pickaxe").Id, 1);
                CheatCommands.GrantItem(playerId, ItemDesc.GetByName("Flint Hammer").Id, 1);
                CheatCommands.GrantItem(playerId, ItemDesc.GetByName("Flint Knife").Id, 1);
                CheatCommands.GrantItem(playerId, ItemDesc.GetByName("Flint Bow").Id, 1);
                CheatCommands.GrantItem(playerId, ItemDesc.GetByName("Flint Scissors").Id, 1);
                CheatCommands.GrantItem(playerId, ItemDesc.GetByName("Flint Hoe").Id, 1);
                CheatCommands.GrantItem(playerId, ItemDesc.GetByName("Flint Rod").Id, 1);
                CheatCommands.GrantItem(playerId, ItemDesc.GetByName("Flint Machete").Id, 1);
                CheatCommands.GrantItem(playerId, ItemDesc.GetByName("Flint Quill").Id, 1);
                CheatCommands.GrantItem(playerId, ItemDesc.GetByName("Primitive Construction Tool").Id, 1);
            }
            if (GUILayout.Button("DEVELOPER TOOLS"))
            {
                CheatCommands.GrantAndEquipItem(playerId, ItemDesc.GetByName("Developer Axe").Id, 1);
                CheatCommands.GrantAndEquipItem(playerId, ItemDesc.GetByName("Developer Saw").Id, 1);
                CheatCommands.GrantAndEquipItem(playerId, ItemDesc.GetByName("Developer Chisel").Id, 1);
                CheatCommands.GrantAndEquipItem(playerId, ItemDesc.GetByName("Developer Pickaxe").Id, 1);
                CheatCommands.GrantAndEquipItem(playerId, ItemDesc.GetByName("Developer Hammer").Id, 1);
                CheatCommands.GrantAndEquipItem(playerId, ItemDesc.GetByName("Developer Knife").Id, 1);
                CheatCommands.GrantAndEquipItem(playerId, ItemDesc.GetByName("Developer Bow").Id, 1);
                CheatCommands.GrantAndEquipItem(playerId, ItemDesc.GetByName("Developer Scissors").Id, 1);
                CheatCommands.GrantAndEquipItem(playerId, ItemDesc.GetByName("Developer Hoe").Id, 1);
                CheatCommands.GrantAndEquipItem(playerId, ItemDesc.GetByName("Developer Rod").Id, 1);
                CheatCommands.GrantAndEquipItem(playerId, ItemDesc.GetByName("Developer Machete").Id, 1);
                CheatCommands.GrantAndEquipItem(playerId, ItemDesc.GetByName("Developer Quill").Id, 1);
                CheatCommands.GrantAndEquipItem(playerId, ItemDesc.GetByName("Developer Mallet").Id, 1);
            }
            if (GUILayout.Button("ADMIN LOOT"))
            {
                CheatCommands.GrantItem(playerId, ItemDesc.GetByName("Miracle Drink").Id, 10);
                CheatCommands.GrantItem(playerId, ItemDesc.GetByName("Master Tool").Id, 1);
                CheatCommands.GrantItem(playerId, ItemDesc.GetByName("Boots of Haste").Id, 1);
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Discover All"))
            {
                CheatCommands.GrantKnowledge(playerId, false);
            }
            if (GUILayout.Button("  Learn All  "))
            {
                CheatCommands.GrantKnowledge(playerId, true);
            }
            EditorGUILayout.EndHorizontal();
            if (GUILayout.Button("Discover Map"))
            {
                CheatCommands.DiscoverMap(playerId);
                Debug.Log("Discover map request sent. Wait a few seconds and restart your client");
            }
            /*
            if (GUILayout.Button("Skip Tutorial"))
            {
                CheatCommands.CheatSkipOnboarding();
            }
            */
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Clear and regenerate herds"))
            {
                SpacetimeService.conn.Reducers.AdminResetAllHerdLocations();
            }
            if (GUILayout.Button("Clear All Resources"))
            {
                SpacetimeService.conn.Reducers.AdminClearAllResources();
            }
            EditorGUILayout.EndHorizontal();

            if (GUILayout.Button("Clear Inventory"))
            {
                var inventory = Player.Local.Inventory;
                for (var i = 0; i < inventory.Pockets.Count; i++)
                {
                    LocalPlayerAction.DropItems(new UIPocketKey
                    {
                        inventoryEntityId = inventory.EntityId,
                        index = i,
                        ownerId = Player.LocalEntityId,
                    });
                }
            }

            if (GUILayout.Button("100000 Shards"))
            {
                CheatCommands.GrantShards(playerId, 100000);
            }

            /*
            if (GUILayout.Button("Start Chat Cleanup Agent"))
            {
                SpacetimeService.conn.Reducers.ChatCleanupAgentInsert();
            }

            if (GUILayout.Button("Test Cap Skill"))
            {
                SpacetimeService.conn.Reducers.AdminCapSkill((int)SkillType.Construction, 30);
            }

            if (GUILayout.Button("Test Player Notification Username"))
            {
                SpacetimeService.global.Reducers.AdminNotifyPlayer(Player.Local.State.Username, $"Title {UnityEngine.Random.Range(1, 1000)}", $"Test Message {UnityEngine.Random.Range(1, 1000)}");
            }

            if (GUILayout.Button("Test Player Notification Identity"))
            {
                SpacetimeService.global.Reducers.AdminNotifyPlayerByIdentity(SpacetimeService.Identity.ToString(), $"Title {UnityEngine.Random.Range(1000, 2000)}", $"Test Message {UnityEngine.Random.Range(1000, 2000)}");
            }

            if (GUILayout.Button("Test Remove All 1170001 Items"))
            {
                SpacetimeService.conn.Reducers.AdminDeleteAllItemsOfType("player72057594038603669", 1170001, false);
            }
            */

            if (GUILayout.Button("Grant Clockwork Title"))
            {
                CheatCommands.GrantClockworkTitle(playerId);
            }


            //if (GUILayout.Button("Replay Move") && System.IO.File.Exists("dbgReplay.txt"))
            //{
            //    System.IO.BinaryReader br = new System.IO.BinaryReader(new System.IO.FileStream("dbgReplay.txt", System.IO.FileMode.Open));
            //    var playerPosX = br.ReadInt32();
            //    var playerPosZ = br.ReadInt32();
            //    br.Close();
            //    CheatCommands.TeleportFloat((ulong)playerId, playerPosX, playerPosZ);
            //}

            if (GUILayout.Button("Clear Buffs & Debuffs"))
            {
                CheatCommands.ClearBuffsAndDebuffs(playerId);
            }

            if (GUILayout.Button("Place Ruined Town"))
            {
                //Flatten ground
                var playerPos = Player.Local.LargeHexTileCoordinates.CenterTile;
                var blueprintJson = BlueprintManager.LoadAsString("Flat (Ruined Town)", true);
                var settingsJson = Newtonsoft.Json.JsonConvert.SerializeObject(BlueprintManager.BlueprintSettings.Default);
                SpacetimeService.conn.Reducers.BlueprintPlace(playerPos, blueprintJson, settingsJson, 0, 0);
                //Place building
                CheatCommands.PlaceBuilding(playerPos, 1989227677);
            }

            EditorGUILayout.Space();
            NpcEmpireFoldout = EditorGUILayout.Foldout(NpcEmpireFoldout, "NPC Empire");
            if (NpcEmpireFoldout)
            {
                NpcEmpireEditorFields.DrawFields();
                if (GUILayout.Button("Form NPC Empire"))
                {
                    NpcEmpireEditorFields.FormEmpire(SpacetimeService.global.Reducers);
                }
            }

            EditorGUILayout.Space();

            if (GUILayout.Button("Kill"))
            {
                CheatCommands.KillEntity(playerId);
            }

            if (GUILayout.Button("Max Teleport Energy"))
            {
                SpacetimeService.conn.Reducers.CheatGrantTeleportEnergy(playerId, 10000);
            }

            EditorGUILayout.Separator();

            TabIndex = GUILayout.Toolbar(TabIndex, new[] { "Items", "Vault", "Cargo", "XP", "Warp", "Quests", "Scan" });
            Tab.Render(playerId, playerId > 0);
        }

        private void EditorToggle(string text, string prefsKey)
        {
            bool oldVal = EditorPrefs.GetBool(prefsKey, false);
            bool newVal = GUILayout.Toggle(oldVal, text);
            if (oldVal != newVal)
            {
                EditorPrefs.SetBool(prefsKey, newVal);
            }
        }

    }
}