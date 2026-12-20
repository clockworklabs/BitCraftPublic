using System;
using System.Collections.Generic;
using BitCraft.VFX;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BitCraft.Sandbox
{
    /// <summary>
    /// Offline play-test for click-a-tile throws (Snowball). No SpacetimeDB connection: a tiny fake server stands in
    /// for the module and mirrors the rules the real throw relies on:
    ///  - <c>eat</c> takes one snowball; its output deed auto-collects, unlocking the throw emote the first time.
    ///  - <c>emote_start</c> fails unless that emote is unlocked; on success every client gets <c>emote_start_event</c>.
    ///  - Reducer calls and events are delayed by the latency slider, and calls from one client run in order.
    /// The local player predicts its own throw and ignores its echo; bots throw through the same event path as real
    /// remote players. Visuals, range and the aim indicator are the shipped <see cref="ThrowVisuals"/> code.
    ///
    /// Controls: WASD move, P pack snowballs (1 Winter Snow -> 3 Snowball), T aim, left-click throw,
    /// right-click / Esc cancel.
    /// </summary>
    public class ThrowSandbox : MonoBehaviour
    {
        private const ulong LocalId = 1;
        private const string ItemName = "Snowball";
        private const float MoveSpeed = 6f;
        private const int GridRadiusMeters = 40;

        [SerializeField] private VfxLibrary vfxLibrary;
        [SerializeField, Range(0, 500)] private int oneWayLatencyMs = 80;
        [SerializeField] private int botCount = 3;
        [SerializeField] private int startingWinterSnow = 5;

        private readonly FakeServer _server = new();
        private readonly Dictionary<ulong, Body> _bodies = new();
        private readonly List<string> _log = new();
        private readonly ThrowAimIndicatorView _indicator = new();

        private Body _local;
        private Camera _camera;
        private FakeServer.ClientState _localView = new(); // what our client has received so far
        private bool _aiming;
        private bool _botsEnabled = true;
        private bool _emoteBeforeEat;
        private Rect _panelRect = new(10, 10, 330, 470);

        private class Body
        {
            public ulong Id;
            public string Name;
            public Transform Transform;
            public Vector3 WanderTarget;
            public float NextThrowTime;
            public SmallHexTile Tile => (SmallHexTile)HexCoordinates.FromPosition(Transform.position, 0);
            public Vector3 HandPosition => Transform.position + Vector3.up * 1.5f;
        }

        #region Setup

        private void Awake()
        {
            InitVfx();
            BuildWorld();

            _server.Latency = () => oneWayLatencyMs / 1000f;
            _server.Log = Log;
            _server.OnStateChanged = (id, state) => { if (id == LocalId) _localView = state; };
            _server.OnEmoteStartEvent = OnEmoteStartEvent;

            _local = SpawnBody(LocalId, "You", new Color(0.25f, 0.55f, 1f), Vector3.zero);
            _server.Connect(LocalId, startingWinterSnow);

            var botColors = new[] { new Color(1f, 0.4f, 0.35f), new Color(0.4f, 0.85f, 0.4f), new Color(1f, 0.7f, 0.25f), new Color(0.8f, 0.45f, 1f) };
            for (var i = 0; i < botCount; i++)
            {
                var id = (ulong)(100 + i);
                var angle = i * Mathf.PI * 2f / Mathf.Max(1, botCount);
                var bot = SpawnBody(id, "Bot " + (i + 1), botColors[i % botColors.Length], new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * 9f);
                bot.WanderTarget = bot.Transform.position;
                bot.NextThrowTime = Time.time + Random.Range(1.5f, 4f);
                _server.Connect(id, 0, snowballs: 999);
            }

            Log("Sandbox ready. P = pack snowballs, T = aim, click a tile to throw.");
        }

        private void InitVfx()
        {
            if (Vfx.VfxObject != null)
            {
                return;
            }

            try
            {
                Vfx.Init(vfxLibrary);
            }
            catch (Exception e)
            {
                // The library and pool root are set before ParticleEffects/UserPrefs, which may not exist offline.
                Debug.LogWarning($"[ThrowSandbox] Vfx.Init partially failed (expected offline): {e.Message}");
            }

            if (FindObjectOfType<VfxUpdateManager>() == null)
            {
                new GameObject("VfxUpdateManager").AddComponent<VfxUpdateManager>();
            }
        }

        private void BuildWorld()
        {
            _camera = Camera.main;
            if (_camera == null)
            {
                _camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            }

            if (FindObjectOfType<Light>() == null)
            {
                var light = new GameObject("Sun").AddComponent<Light>();
                light.type = LightType.Directional;
                light.transform.rotation = Quaternion.Euler(50, -30, 0);
            }

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = Vector3.one * (GridRadiusMeters * 2 / 10f);
            ground.GetComponent<Renderer>().material = MakeMaterial(new Color(0.36f, 0.45f, 0.4f)); // dark enough for white snow and aim lines to read

            BuildHexGrid();
        }

        private void BuildHexGrid()
        {
            var tiles = new HashSet<SmallHexTile>();
            for (var x = -GridRadiusMeters; x <= GridRadiusMeters; x += 2)
            {
                for (var z = -GridRadiusMeters; z <= GridRadiusMeters; z += 2)
                {
                    tiles.Add((SmallHexTile)HexCoordinates.FromPosition(new Vector3(x, 0, z), 0));
                }
            }

            var vertices = new List<Vector3>();
            var indices = new List<int>();
            foreach (var tile in tiles)
            {
                var center = ThrowVisuals.TileCenter(tile, 0f) + Vector3.up * 0.02f;
                if (center.sqrMagnitude > GridRadiusMeters * GridRadiusMeters)
                {
                    continue;
                }

                var start = vertices.Count;
                for (var i = 0; i < 6; i++)
                {
                    vertices.Add(center + HexMetrics.SmallHexTileCorners[i]);
                    indices.Add(start + i);
                    indices.Add(start + (i + 1) % 6);
                }
            }

            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetIndices(indices, MeshTopology.Lines, 0);

            var grid = new GameObject("HexGrid");
            grid.AddComponent<MeshFilter>().sharedMesh = mesh;
            var unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            grid.AddComponent<MeshRenderer>().sharedMaterial = new Material(unlit) { color = new Color(0.28f, 0.35f, 0.31f) };
        }

        private Body SpawnBody(ulong id, string bodyName, Color color, Vector3 position)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = bodyName;
            Destroy(go.GetComponent<Collider>()); // only the ground is raycast
            go.transform.position = position + Vector3.up;
            go.GetComponent<Renderer>().material = MakeMaterial(color);
            var body = new Body { Id = id, Name = bodyName, Transform = go.transform };
            _bodies[id] = body;
            return body;
        }

        private static Material MakeMaterial(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material = new Material(shader);
            material.SetColor("_BaseColor", color);
            material.color = color;
            return material;
        }

        #endregion

        #region Frame

        private void Update()
        {
            _server.Tick(Time.time);
            MoveLocal();
            UpdateBots();
            UpdateAim();

            if (!_aiming && Input.GetKeyDown(KeyCode.P))
            {
                Pack();
            }

            if (!_aiming && Input.GetKeyDown(KeyCode.T))
            {
                BeginAim();
            }
        }

        private void LateUpdate()
        {
            var focus = _local.Transform.position;
            _camera.transform.position = focus + new Vector3(0, 34, -28); // range ring is ~26 m across
            _camera.transform.LookAt(focus);
        }

        private void MoveLocal()
        {
            var input = new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical"));
            if (input.sqrMagnitude > 0.01f)
            {
                _local.Transform.position += input.normalized * (MoveSpeed * Time.deltaTime);
            }
        }

        #endregion

        #region Local client (mirrors ThrowController)

        private void Pack()
        {
            if (_localView.WinterSnow <= 0)
            {
                Log("<color=orange>Client: no Winter Snow to pack</color>");
                return;
            }

            _server.Call(LocalId, "craft (Pack Snowballs)", s => s.PackSnowballs());
        }

        private void BeginAim()
        {
            if (_localView.Snowballs <= 0)
            {
                Log("<color=orange>Client: no Snowball to throw</color>");
                return;
            }

            _aiming = true;
            _indicator.Show();
        }

        private void CancelAim()
        {
            _aiming = false;
            _indicator.Hide();
        }

        private void UpdateAim()
        {
            if (!_aiming)
            {
                return;
            }

            if (_localView.Snowballs <= 0 || Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
            {
                CancelAim();
                return;
            }

            var hovered = HoveredTile();
            var inRange = hovered.HasValue && ThrowVisuals.IsInRange(_local.Tile, hovered.Value);
            _indicator.Draw(_local.Transform.position - Vector3.up, hovered.HasValue ? ThrowVisuals.TileCenter(hovered.Value, 0f) : null, inRange);

            if (!Input.GetMouseButtonDown(0) || PointerOverPanel() || !hovered.HasValue)
            {
                return;
            }

            if (!inRange)
            {
                Log("<color=orange>Client: Too far to throw</color>");
                return;
            }

            ThrowAt(hovered.Value);
            CancelAim();
        }

        private void ThrowAt(SmallHexTile tile)
        {
            // Same order as ThrowController: eat first so its deed unlocks the emote before emote_start is validated.
            if (_emoteBeforeEat)
            {
                _server.Call(LocalId, $"emote_start(face {Describe(tile)})", s => s.EmoteStart(tile));
                _server.Call(LocalId, "eat(Snowball)", s => s.Eat());
            }
            else
            {
                _server.Call(LocalId, "eat(Snowball)", s => s.Eat());
                _server.Call(LocalId, $"emote_start(face {Describe(tile)})", s => s.EmoteStart(tile));
            }

            PlayThrow(_local, tile);
            Log("Client: predicted local throw");
        }

        private void OnEmoteStartEvent(ulong actorId, SmallHexTile face)
        {
            if (actorId == LocalId)
            {
                Log("<color=grey>Client: own emote_start_event ignored (predicted)</color>");
                return;
            }

            if (_bodies.TryGetValue(actorId, out var thrower))
            {
                PlayThrow(thrower, face);
            }
        }

        private void PlayThrow(Body thrower, SmallHexTile tile)
        {
            ThrowVisuals.Play(ItemName, thrower.HandPosition, ThrowVisuals.TileCenter(tile, 0f), thrower.Transform, _ => 0f);
        }

        private SmallHexTile? HoveredTile()
        {
            var ray = _camera.ScreenPointToRay(Input.mousePosition);
            if (!Physics.Raycast(ray, out var hit, 500f))
            {
                return null;
            }

            return (SmallHexTile)HexCoordinates.FromPosition(hit.point, 0);
        }

        private bool PointerOverPanel()
        {
            var mouse = Input.mousePosition;
            return _panelRect.Contains(new Vector2(mouse.x, Screen.height - mouse.y));
        }

        #endregion

        #region Bots (remote players)

        private void UpdateBots()
        {
            foreach (var bot in _bodies.Values)
            {
                if (bot.Id == LocalId)
                {
                    continue;
                }

                var toTarget = bot.WanderTarget - bot.Transform.position;
                toTarget.y = 0;
                if (toTarget.magnitude < 0.3f)
                {
                    var flat = Random.insideUnitCircle * 14f;
                    bot.WanderTarget = new Vector3(flat.x, bot.Transform.position.y, flat.y);
                }
                else
                {
                    bot.Transform.position += toTarget.normalized * (2.2f * Time.deltaTime);
                }

                if (!_botsEnabled || Time.time < bot.NextThrowTime)
                {
                    continue;
                }

                bot.NextThrowTime = Time.time + Random.Range(2f, 5f);
                var target = PickBotTarget(bot);
                _server.Call(bot.Id, null, s => s.Eat());
                _server.Call(bot.Id, null, s => s.EmoteStart(target));
            }
        }

        private SmallHexTile PickBotTarget(Body bot)
        {
            if (ThrowVisuals.IsInRange(bot.Tile, _local.Tile) && Random.value < 0.5f)
            {
                return _local.Tile;
            }

            var offset = Random.insideUnitCircle * ThrowVisuals.RangeRadius * 0.8f;
            return (SmallHexTile)HexCoordinates.FromPosition(bot.Transform.position + new Vector3(offset.x, 0, offset.y), 0);
        }

        #endregion

        #region UI

        private void OnGUI()
        {
            GUILayout.BeginArea(_panelRect, GUI.skin.box);
            GUILayout.Label("<b>Throw sandbox</b> (fake server)", Rich());
            GUILayout.Label($"Winter Snow: {_localView.WinterSnow}    Snowball: {_localView.Snowballs}");
            GUILayout.Label($"Throw emote unlocked: {(_localView.EmoteUnlocked ? "yes" : "no (first eat unlocks it)")}");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+5 Winter Snow"))
            {
                _server.Call(LocalId, "gather (Winter Snow)", s => { s.WinterSnow += 5; return null; });
            }

            if (GUILayout.Button("Pack (P)"))
            {
                Pack();
            }

            if (GUILayout.Button(_aiming ? "Aiming…" : "Throw (T)"))
            {
                BeginAim();
            }

            GUILayout.EndHorizontal();

            GUILayout.Label($"One-way latency: {oneWayLatencyMs} ms");
            oneWayLatencyMs = Mathf.RoundToInt(GUILayout.HorizontalSlider(oneWayLatencyMs, 0, 500));
            _botsEnabled = GUILayout.Toggle(_botsEnabled, " Bots throw");
            _emoteBeforeEat = GUILayout.Toggle(_emoteBeforeEat, " Wrong order: emote_start before eat");
            if (GUILayout.Button("Reset (lock emote, 5 snow, 0 snowballs)"))
            {
                CancelAim();
                _server.Connect(LocalId, startingWinterSnow);
                Log("Reset local player");
            }

            GUILayout.Space(6);
            foreach (var line in _log)
            {
                GUILayout.Label(line, Rich());
            }

            GUILayout.EndArea();

            foreach (var body in _bodies.Values)
            {
                var screen = _camera.WorldToScreenPoint(body.Transform.position + Vector3.up * 1.4f);
                if (screen.z > 0)
                {
                    GUI.Label(new Rect(screen.x - 40, Screen.height - screen.y - 20, 80, 20), body.Name, Centered());
                }
            }
        }

        private static GUIStyle Rich() => new(GUI.skin.label) { richText = true, wordWrap = true };
        private static GUIStyle Centered() => new(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };

        private void Log(string line)
        {
            _log.Add($"{Time.time:0.00}s {line}");
            while (_log.Count > 14)
            {
                _log.RemoveAt(0);
            }
        }

        private static string Describe(SmallHexTile tile) => $"{tile.Coordinates.X},{tile.Coordinates.Z}";

        #endregion

        /// <summary>Stand-in for the module: per-player state, ordered reducer calls and delayed events.</summary>
        private class FakeServer
        {
            public class ClientState
            {
                public int WinterSnow;
                public int Snowballs;
                public bool EmoteUnlocked;
                public ulong Id;
                public FakeServer Server;

                public ClientState Clone() => (ClientState)MemberwiseClone();

                public string PackSnowballs()
                {
                    if (WinterSnow < 1) return "Not enough Winter Snow";
                    WinterSnow -= 1;
                    Snowballs += 3;
                    return null;
                }

                public string Eat()
                {
                    if (Snowballs < 1) return "Item not found";
                    Snowballs -= 1;
                    // Output deed is deposited, auto-collected into the vault; duplicates are discarded.
                    EmoteUnlocked = true;
                    return null;
                }

                public string EmoteStart(SmallHexTile face)
                {
                    if (!EmoteUnlocked) return "You don't have this emote";
                    Server.Broadcast(Id, face);
                    return null;
                }
            }

            public Func<float> Latency;
            public Action<string> Log;
            public Action<ulong, ClientState> OnStateChanged;
            public Action<ulong, SmallHexTile> OnEmoteStartEvent;

            private readonly Dictionary<ulong, ClientState> _clients = new();
            private readonly List<(float time, int order, Action action)> _queue = new();
            private float _now;
            private int _order;
            private readonly Dictionary<ulong, float> _lastArrival = new();

            public void Connect(ulong id, int winterSnow, int snowballs = 0)
            {
                _clients[id] = new ClientState { Id = id, Server = this, WinterSnow = winterSnow, Snowballs = snowballs };
                OnStateChanged?.Invoke(id, _clients[id].Clone());
            }

            /// <summary>Sends a reducer call; it runs after the upstream delay, in order per client. Null name = don't log.</summary>
            public void Call(ulong caller, string reducer, Func<ClientState, string> body)
            {
                // A connection's messages arrive in order even if the latency slider moves.
                var arrival = Mathf.Max(_now + Latency(), _lastArrival.TryGetValue(caller, out var last) ? last : 0f);
                _lastArrival[caller] = arrival;
                Schedule(arrival, () =>
                {
                    var state = _clients[caller];
                    var error = body(state);
                    var clone = state.Clone();
                    if (reducer != null)
                    {
                        Log(error == null ? $"Server: {reducer} ok" : $"<color=red>Server: {reducer} failed: {error}</color>");
                    }

                    // The caller sees its new state one downstream delay later.
                    Schedule(_now + Latency(), () => OnStateChanged?.Invoke(caller, clone));
                });
            }

            public void Broadcast(ulong actorId, SmallHexTile face)
            {
                Schedule(_now + Latency(), () => OnEmoteStartEvent?.Invoke(actorId, face));
            }

            public void Tick(float now)
            {
                _now = now;
                while (true)
                {
                    var next = -1;
                    for (var i = 0; i < _queue.Count; i++)
                    {
                        if (_queue[i].time <= now && (next < 0 || _queue[i].order < _queue[next].order))
                        {
                            next = i;
                        }
                    }

                    if (next < 0)
                    {
                        return;
                    }

                    var action = _queue[next].action;
                    _queue.RemoveAt(next);
                    action();
                }
            }

            private void Schedule(float time, Action action) => _queue.Add((time, _order++, action));
        }
    }
}