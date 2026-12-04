using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BitCraft.Spacetime;
using System.Linq;
using System.Text;

namespace BitCraft
{
    public class WorldSpaceTooltipManager : MonoBehaviour
    {
        public static WorldSpaceTooltipManager Instance;
        public static event System.Action VisibilityChanged;

        private static List<IWorldSpaceTooltipProvider> TooltipProviders = new List<IWorldSpaceTooltipProvider>(64);
        private static Dictionary<Vector3, GroupedTooltipInfo> GroupedTooltipProviders = new Dictionary<Vector3, GroupedTooltipInfo>(64);
        private static Stack<PooledObject> Pool;
        private static Stack<GroupedTooltipInfo> GroupPool = new Stack<GroupedTooltipInfo>(32);
        private static Transform ActiveParent;
        private static Transform PoolParent;
        private static Dictionary<object, PooledObject> VisibleTooltips; //Key can be IWorldSpaceTooltipProvider or GroupedTooltipInfo
        private static List<IWorldSpaceTooltipProvider> NewGroupedTooltipProviders = new List<IWorldSpaceTooltipProvider>(4);

        //Pre-allocated collections for updates
        private static List<(int score, Vector3 pos, float distance, object provider)> VisibleScoreList =
            new List<(int score, Vector3 pos, float distance, object provider)>(64); //provider can be IWorldSpaceTooltipProvider or GroupedTooltipInfo
        private static Dictionary<object, int> VisibleIndex = new Dictionary<object, int>(64); //Key can be IWorldSpaceTooltipProvider or GroupedTooltipInfo
        private static List<object> TooltipsToRecycle = new List<object>(64); //Value can be IWorldSpaceTooltipProvider or GroupedTooltipInfo
        private static StringBuilder GroupedTooltipBuilder = new StringBuilder(256);
        private static List<TooltipLine> GroupTooltipLines = new List<TooltipLine>(8);

        private static float LastUpdateTimestamp1Sec;
        public static bool UpdateFlag1Sec { get; private set; } //True for a single frame once a second

        struct PooledObject
        {
            public Transform Root;
            public WorldSpaceTooltipObject Tooltip;

            public PooledObject(Transform root, WorldSpaceTooltipObject tooltip)
            {
                Root = root;
                Tooltip = tooltip;
            }
        }

        struct TooltipLine
        {
            public string Text;
            public int Count;
        }

        class GroupedTooltipInfo
        {
            public List<IWorldSpaceTooltipProvider> Providers = new List<IWorldSpaceTooltipProvider>(2);
            public int MaxPriority;
            public bool ShouldUpdateText;

            public void Reset()
            {
                Providers.Clear();
                MaxPriority = 0;
                ShouldUpdateText = false;
            }
        }

        [Header("General")]
        public WorldSpaceTooltipObject TooltipPrefab;
        public int MaxTooltipCount = 30;
        public float MaxDistance = 100f;
        [Header("Score")]
        public float DistanceScoreMultiplier = 1000f;
        [Header("Distance modifiers")]
        public AnimationCurve DistanceToYOffset = AnimationCurve.EaseInOut(0f, 5f, 100f, 15f);
        public AnimationCurve DistanceToScale = AnimationCurve.Constant(0f, 100f, 1f);
        [Header("Color")]
        public Color ColorNormal;
        public Color ColorYours;

        private bool _isVisible;
        public bool IsVisible
        {
            get => !NewSystem && (_isVisible || IsVisibleHold) && CameraManager.Mode == CameraManager.C_CameraMode.Game;
            set => _isVisible = value;
        }

        public bool IsVisibleHold { get; private set; }

        private bool NewSystem { get; set; } = true;


        private void Awake()
        {
#if UNITY_EDITOR
            //Not sure why this gets called in editor, but without this check exiting playmode throws "Some objects were not cleaned up" error
            if (!UnityEditor.EditorApplication.isPlaying) { return; }
#endif

            if (Instance != null)
            {
                Debug.LogError("Only one instance of WorldSpaceTooltipManager is allowed");
                Destroy(this);
                return;
            }

            Instance = this;

            ActiveParent = new GameObject("WorldSpaceTooltips").transform;
            DontDestroyOnLoad(ActiveParent.gameObject);

            var go = new GameObject("WorldSpaceTooltipPool");
            go.SetActive(false);
            DontDestroyOnLoad(go);
            PoolParent = go.transform;

            VisibleTooltips = new Dictionary<object, PooledObject>(MaxTooltipCount);
            Pool = new Stack<PooledObject>(MaxTooltipCount);
            for (int i = 0; i < MaxTooltipCount; i++)
            {
                var root = new GameObject("WorldSpaceTooltipParent").transform;
                root.parent = PoolParent;
                var tt = GameObject.Instantiate(TooltipPrefab.gameObject, root);
                Pool.Push(new PooledObject(root, tt.GetComponent<WorldSpaceTooltipObject>()));
            }

            WorldSpaceCraftingTooltips.Init();
            FloatingOriginManager.OriginShifted += FloatingOriginManager_OnOriginShifted;
        }

        void LateUpdate()
        {
            if (Player.Local == null)
            {
                return;
            }

            #region Update flags
            if (Time.time - LastUpdateTimestamp1Sec > 1f)
            {
                LastUpdateTimestamp1Sec = Time.time;
                UpdateFlag1Sec = true;
            }
            else
            {
                UpdateFlag1Sec = false;
            }
            #endregion

            #region Process newly-added grouped providers
            foreach (var provider in NewGroupedTooltipProviders)
            {
                var pos = provider.WorldSpaceTooltip_Position;
                if (!GroupedTooltipProviders.TryGetValue(pos, out var group))
                {
                    if (!GroupPool.TryPop(out group))
                    {
                        group = new GroupedTooltipInfo();
                    }
                    GroupedTooltipProviders.Add(pos, group);
                }
                group.Providers.Add(provider);
                group.MaxPriority = Mathf.Max(group.MaxPriority, provider.WorldSpaceTooltip_Priority);
                group.ShouldUpdateText = true;
            }
            NewGroupedTooltipProviders.Clear();
            #endregion

            Camera cam = Camera.main;
            var camPos = cam.transform.position;
            var playerPos = Player.Local.transform.position.xz();
            int c;

            #region Determine visible objects and compute their scores
            VisibleScoreList.Clear();
            if (IsVisible)
            {
                #region Non-grouped tooltips
                c = TooltipProviders.Count;
                for (int i = 0; i < c; i++)
                {
                    var provider = TooltipProviders[i];
                    var pos = provider.WorldSpaceTooltip_Position;
                    var vp = cam.WorldToViewportPoint(pos);
                    if (vp.x < 0f | vp.y < 0f | vp.z < 0f | vp.x > 1f | vp.y > 1f)
                    {
                        continue; //Position not in view
                    }

                    var distance = (pos.xz() - playerPos).magnitude;
                    if (distance > MaxDistance)
                    {
                        continue;
                    }
                    var score = GetScore(provider.WorldSpaceTooltip_Priority, distance);
                    VisibleScoreList.Add((score, pos, distance, provider));
                }
                #endregion

                #region Grouped tooltips
                c = GroupedTooltipProviders.Count;
                foreach (var group in GroupedTooltipProviders)
                {
                    var pos = group.Key;
                    var vp = cam.WorldToViewportPoint(pos);
                    if (vp.x < 0f | vp.y < 0f | vp.z < 0f | vp.x > 1f | vp.y > 1f)
                    {
                        continue; //Position not in view
                    }

                    var distance = (pos.xz() - playerPos).magnitude;
                    if (distance > MaxDistance)
                    {
                        continue;
                    }
                    var score = GetScore(group.Value.MaxPriority, distance);
                    VisibleScoreList.Add((score, pos, distance, group.Value));
                }
                #endregion


                VisibleScoreList.Sort((a, b) => b.score - a.score);
            }

            //Convert list into dict for faster lookup
            c = VisibleScoreList.Count;
            VisibleIndex.Clear();
            VisibleIndex.EnsureCapacity(c);
            for (int i = 0; i < c; i++)
            {
                VisibleIndex.Add(VisibleScoreList[i].provider, i);
            }
            #endregion

            #region Remove no-longer-visible tooltips
            foreach (var v in VisibleTooltips)
            {
                //Remove tooltips if they're either no longer visible, or if their score is lower than MaxTooltipCount threshold
                if (!VisibleIndex.TryGetValue(v.Key, out int index) || index >= MaxTooltipCount)
                {
                    TooltipsToRecycle.Add(v.Key);
                }
            }
            foreach (var tt in TooltipsToRecycle)
            {
                DisappearTooltip(tt);
            }
            TooltipsToRecycle.Clear();
            #endregion

            #region Update existing and add newly-visible tooltips
            c = VisibleScoreList.Count;
            for (int i = 0; i < c; i++) //Loop through tooltips and add new ones until Pool is empty
            {
                var s = VisibleScoreList[i];
                var providerGroup = s.provider as GroupedTooltipInfo;
                var providerSingle = s.provider as IWorldSpaceTooltipProvider;
                bool updateText = false;
                bool isGrouped = providerGroup != null;

                #region Add new tooltips. Also determine if text needs to be updated for existing tooltips
                if (!VisibleTooltips.TryGetValue(s.provider, out var po))
                {
                    if (Pool.Count == 0)
                    {
                        break;
                    }
                    po = Pool.Pop();
                    po.Root.parent = ActiveParent;
                    po.Tooltip.TextMesh.color = providerSingle?.WorldSpaceTooltip_IsYourObject == true ? ColorYours : ColorNormal;
                    updateText = true;
                    VisibleTooltips.Add(s.provider, po);
                }
                else if (isGrouped)
                {
                    if (providerGroup.ShouldUpdateText)
                    {
                        updateText = true;
                    }
                    else
                    {
                        foreach (var provider in providerGroup.Providers)
                        {
                            if (provider.WorldSpaceTooltip_ShouldUpdateText())
                            {
                                updateText = true;
                                break;
                            }
                        }
                    }
                }
                else
                {
                    updateText = providerSingle.WorldSpaceTooltip_ShouldUpdateText();
                }
                #endregion

                #region Update text
                if (updateText)
                {
                    if (!isGrouped)
                    {
                        po.Tooltip.SetText(providerSingle.WorldSpaceTooltip_GetText());
                    }
                    else
                    {
                        //Group tooltips
                        foreach (var provider in providerGroup.Providers)
                        {
                            string text = provider.WorldSpaceTooltip_GetText();
                            for (int j = 0; j < GroupTooltipLines.Count; j++)
                            {
                                var line = GroupTooltipLines[j];
                                if (line.Text == text)
                                {
                                    line.Count++;
                                    GroupTooltipLines[j] = line;
                                    goto lineExists;
                                }
                            }
                            GroupTooltipLines.Add(new TooltipLine() { Text = text, Count = 1 });
                        lineExists:;
                        }

                        //Construct string
                        for (int j = 0; j < GroupTooltipLines.Count - 1; j++)
                        {
                            AppendTooltipLine(GroupTooltipLines[j]);
                            GroupedTooltipBuilder.AppendLine();
                        }
                        AppendTooltipLine(GroupTooltipLines[^1]);

                        //Update text and reset state
                        po.Tooltip.SetText(GroupedTooltipBuilder.ToString());
                        GroupedTooltipBuilder.Clear();
                        GroupTooltipLines.Clear();
                        providerGroup.ShouldUpdateText = false;
                    }
                }
                #endregion

                po.Root.transform.position = s.pos;
                var yOffset = DistanceToYOffset.Evaluate(s.distance);
                po.Tooltip.SetYOffset(yOffset);
                var scale = DistanceToScale.Evaluate(s.distance);
                po.Tooltip.SetScaleModifier(scale);
            }
            #endregion

            #region Update billboards
            if (Player.Local != null)
            {
                var quat = cam.transform.rotation;
                var fwd = quat * Vector3.forward;
                var up = quat * Vector3.up;
                foreach (var tt in VisibleTooltips.Values)
                {
                    var ttTransform = tt.Tooltip.transform;
                    ttTransform.LookAt(ttTransform.position + fwd, up);
                }
            }
            #endregion
        }

        private int GetScore(int priority, float distance)
        {
            return priority + (int)((1f - Mathf.Clamp01(distance / MaxDistance)) * DistanceScoreMultiplier);
        }

        private void AppendTooltipLine(TooltipLine line)
        {
            if (line.Count <= 1)
            {
                GroupedTooltipBuilder.Append(line.Text);
            }
            else
            {
                GroupedTooltipBuilder.Append(line.Text);
                GroupedTooltipBuilder.Append(" (");
                GroupedTooltipBuilder.Append(line.Count);
                GroupedTooltipBuilder.Append(')');
            }
        }

        private void DisappearTooltip(object provider)
        {
            if (!VisibleTooltips.Remove(provider, out var po))
            {
                return;
            }

            StartCoroutine(DisappearTooltipCoroutine(po));
        }

        private IEnumerator DisappearTooltipCoroutine(PooledObject po)
        {
            yield return po.Tooltip.AnimateDisappearCoroutine();
            ReturnTooltipToPool(po);
        }

        private void ReturnTooltipToPool(PooledObject po)
        {
            po.Root.parent = PoolParent;
            Pool.Push(po);
        }



        public static void ToggleVisibility()
        {
            Instance.IsVisible = !Instance.IsVisible;
            VisibilityChanged?.Invoke();
        }

        public static void SetVisibilityHold(bool visible)
        {
            Instance.IsVisibleHold = visible;
            VisibilityChanged?.Invoke();
        }

        public static void OnTooltipProviderSpawned(IWorldSpaceTooltipProvider provider)
        {
            if (Instance == null) { return; }

            bool isYourObject = provider.WorldSpaceTooltip_IsYourObject;
            if (!isYourObject && provider.WorldSpaceTooltip_CanBeGrouped)
            {
                //If this is called from OnEnable, porivider's position won't be set.
                //So we add the provider to a list and process it on next update
                NewGroupedTooltipProviders.Add(provider);
            }
            else
            {
                TooltipProviders.Add(provider);
            }
        }

        public static void OnTooltipProviderDestroyed(IWorldSpaceTooltipProvider provider)
        {
            // Might not be using this anymore with the new rish worldspace ui.
            // If instance wasn't created, just do nothing.
            if (Instance == null) { return; }

            bool isYourObject = provider.WorldSpaceTooltip_IsYourObject;
            if (!isYourObject && provider.WorldSpaceTooltip_CanBeGrouped)
            {
                var pos = provider.WorldSpaceTooltip_Position;
                if (GroupedTooltipProviders.TryGetValue(pos, out var group))
                {
                    if (group.Providers.Count == 1)
                    {
                        Instance.DisappearTooltip(provider);
                        GroupedTooltipProviders.Remove(pos);
                        group.Reset();
                        GroupPool.Push(group);
                    }
                    else
                    {
                        group.Providers.Remove(provider);
                        group.MaxPriority = group.Providers.Max(p => p.WorldSpaceTooltip_Priority);
                        group.ShouldUpdateText = true;
                    }
                }
            }
            else
            {
                Instance.DisappearTooltip(provider);
                TooltipProviders.Remove(provider);
            }
        }

        private static void FloatingOriginManager_OnOriginShifted(Vector3 offsetDelta)
        {
            var copy = new Dictionary<Vector3, GroupedTooltipInfo>(GroupedTooltipProviders);

            foreach (var (position, groupedTooltipInfo) in copy)
            {
                GroupedTooltipProviders.Remove(position);
                GroupedTooltipProviders.Add(position + offsetDelta, groupedTooltipInfo);
            }
        }

        private void ShowNewWorldSpaceLabels_OnValueChanged(bool value) => NewSystem = value;
    }
}