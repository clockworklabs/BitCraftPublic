using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using UnityEngine;
using System;
using UnityEngine.Rendering;
using BitCraft;
using System.Reflection;
using Unity.Collections;

#if UNITY_EDITOR
using Unity.EditorCoroutines.Editor;
#endif

public static class Dbg
{
    public static bool IsMomentary = false; //If true, drawn stuff will disappear next frame. Same as setting duration to 0
    public static float DrawDuration => IsMomentary ? 0f : 5f;

    private static readonly Color DefaultColor = Color.magenta;



    public static void DrawPath(List<LargeHexTile> tiles, Color? color = null, float elevation = -1f)
    {
        DrawPath(tiles.Select(a => a.ToCenterPosition(elevation != -1 ? elevation : TerrainChunks.PlayerSurfaceElevation(a) + 0.1f)).ToList(), color);
    }

    public static void DrawPath(List<SmallHexTile> tiles, Color? color = null, float elevation = -1f)
    {
        DrawPath(tiles.Select(a => a.ToCenterPosition(elevation != -1 ? elevation : TerrainChunks.PlayerSurfaceElevation(a.ParentLargeTile) + 0.1f)).ToList(), color);
    }

    public static void DrawPath(List<FloatHexTile> tiles, Color? color = null, float elevation = -1)
    {
        DrawPath(tiles.Select(a => a.ToCenterPosition(elevation != -1 ? elevation : TerrainChunks.PlayerSurfaceElevation(a.ParentLargeTile) + 0.1f)).ToList(), color);
    }

    public static void DrawPath(List<WorldPathFinder.PathfindingResult.PathNode> tiles, Color? color1 = null, Color? color2 = null, float elevation = -1)
    {
        DrawPath(tiles.Select(a => a.Position.ToCenterPosition(elevation != -1 ? elevation : TerrainChunks.PlayerSurfaceElevation(a.Position.ParentLargeTile) + 0.1f)).ToList(), color1, color2);

        float c = 0; //Helps detect duplicate transitions
        for (int i = 1; i < tiles.Count; i++)
        {
            if (tiles[i].MoveType != WorldPathFinder.MoveType.Walk)
            {
                var t1 = tiles[i - 1].Position;
                var t2 = tiles[i].Position;
                var p1 = t1.ToCenterPosition(c + (elevation != -1 ? elevation : TerrainChunks.PlayerSurfaceElevation(t1.ParentLargeTile)));
                var p2 = t2.ToCenterPosition(c + (elevation != -1 ? elevation : TerrainChunks.PlayerSurfaceElevation(t2.ParentLargeTile)));
                DrawLine(p1, p2, Color.cyan, DrawDuration);
                DrawLine(p1, p1 + Vector3.up * 10, Color.cyan, DrawDuration);
                DrawLine(p2, p2 + Vector3.up * 10, Color.cyan, DrawDuration);
                c += 0.2f;
            }
        }
    }

    public static void DrawPath(List<Vector3> tiles, Color? color1 = null, Color? color2 = null)
    {
        var c1 = color1 ?? DefaultColor;
        var c2 = color2 ?? Color.white;
        for (int i = 1; i < tiles.Count; i++)
        {
            DrawLine(tiles[i - 1], tiles[i], i % 2 == 0 ? c1 : c2, DrawDuration);
        }
    }

    public static void DrawLine(Vector2 a, Vector2 b, Color? color = null, uint dimension = 0)
    {
        dimension = DimensionOrDefault(dimension);
        var e1 = TerrainChunks.PlayerSurfaceElevation(LargeHexTile.FromPosition(a, dimension));
        var e2 = TerrainChunks.PlayerSurfaceElevation(LargeHexTile.FromPosition(b, dimension));
        DrawLine(new Vector3(a.x, e1, a.y), new Vector3(b.x, e2, b.y), color);
    }

    public static void DrawLine(Vector3 a, Vector3 b, Color? color = null)
    {
        DrawLine(a, b, color ?? DefaultColor, DrawDuration);
    }

    public static void DrawVerticalLine(Vector2 a, Color? color = null)
    {
        DrawLine(new Vector3(a.x, 0, a.y), new Vector3(a.x, 100, a.y), color ?? DefaultColor, DrawDuration);
    }

    public static void DrawTile(SmallHexTile tile, Color? color = null)
    {
        var tileCenter = tile.ToCenterPosition();
        var verts = HexMetrics.SmallHexTileCorners.Select(a => a + tileCenter).ToList();

        List<float> elevations;
        if (tile.IsCorner)
        {
            var largeTiles = tile.TerrainCoordinates();
            var largeTileList = new List<LargeHexTile>() { largeTiles.Item1, largeTiles.Item2, largeTiles.Item3 };
            elevations = largeTileList.Select(a => TerrainChunks.PlayerSurfaceElevation(a)).Distinct().ToList();
        }
        else
        {
            elevations = new List<float>() { TerrainChunks.PlayerSurfaceElevation(tile.ParentLargeTile) };
        }

        foreach (var elevation in elevations)
        {
            for (int i = 0; i < 6; i++)
            {
                DrawLine(verts[i] + Vector3.up * elevation, verts[i + 1] + Vector3.up * elevation, color);
            }
        }

        if (elevations.Count > 1)
        {
            float minElevation = elevations.Min();
            float maxElevation = elevations.Max();
            for (int i = 0; i < 6; i++)
            {
                DrawLine(verts[i] + Vector3.up * minElevation, verts[i] + Vector3.up * maxElevation, color);
            }
        }
    }

    public static void DrawTile(LargeHexTile tile, Color? color = null)
    {
        var tileCenter = tile.ToCenterPosition();
        var elevation = TerrainChunks.PlayerSurfaceElevation(tile);
        var verts = HexMetrics.LargeHexTileCorners.Select(a => a + tileCenter + Vector3.up * elevation).ToList();

        for (int i = 0; i < 6; i++)
        {
            DrawLine(verts[i], verts[i + 1], color);
        }
    }

    public static void DrawCoordinateSystem(Transform t)
    {
        DrawCoordinateSystem(t.localToWorldMatrix);
    }

    public static void DrawCoordinateSystem(Matrix4x4 localToWorld)
    {
        var center = localToWorld.MultiplyPoint3x4(Vector3.zero);
        var left = center + localToWorld.MultiplyVector(Vector3.right);
        var up = center + localToWorld.MultiplyVector(Vector3.up);
        var forward = center + localToWorld.MultiplyVector(Vector3.forward);
        DrawLine(center, left, Color.red);
        DrawLine(center, up, Color.green);
        DrawLine(center, forward, Color.blue);
    }



    [System.Diagnostics.DebuggerHidden]
    public static void Log(object message)
    {
        Debug.LogError($"[{Time.time}] {message}");
    }



    public static void EditorPause()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPaused = true;
#endif
    }

    public static void EditorSelectObject(GameObject go)
    {
#if UNITY_EDITOR
        UnityEditor.Selection.activeObject = go;
        var p = go.transform.parent;
        while (p != null)
        {
            SetExpanded(p.gameObject, true);
            p = p.parent;
        }
#endif
    }

#if UNITY_EDITOR
    //https://forum.unity.com/threads/hierarchy-selection-select-first-child-of-selection-and-expand-collapse-selection.1059023/
    private static void InitReflection_SetExpanded()
    {
        var editorAssembly = typeof(UnityEditor.EditorWindow).Assembly;
        Type hierarchyWindowType = editorAssembly.GetType("UnityEditor.SceneHierarchyWindow");
        UnityEditor_SceneHierarchyWindow_SetExpandedRecursive = hierarchyWindowType.GetMethod("SetExpandedRecursive");
        Type sceneHierarchyType = editorAssembly.GetType("UnityEditor.SceneHierarchy");
        UnityEditor_SceneHierarchy_ExpandTreeViewItem = sceneHierarchyType.GetMethod("ExpandTreeViewItem", BindingFlags.NonPublic | BindingFlags.Instance);
        UnityEditor_SceneHierarchyWindow_SceneHierarchyWindows = hierarchyWindowType.GetField("s_SceneHierarchyWindows", BindingFlags.NonPublic | BindingFlags.Static);
        UnityEditor_SceneHierarchyWindow_SceneHierarchy = hierarchyWindowType.GetProperty("sceneHierarchy");
    }

    private static MethodInfo UnityEditor_SceneHierarchyWindow_SetExpandedRecursive;
    private static MethodInfo UnityEditor_SceneHierarchy_ExpandTreeViewItem;
    private static FieldInfo UnityEditor_SceneHierarchyWindow_SceneHierarchyWindows;
    private static PropertyInfo UnityEditor_SceneHierarchyWindow_SceneHierarchy;

    private static void SetExpandedRecursive(GameObject obj, bool expand)
    {
        //Includes all child GameObjects
        InitReflection_SetExpanded();
        EditorCoroutineUtility.StartCoroutineOwnerless(SetExpandedRecursive_Internal(obj, expand));
    }

    private static IEnumerator SetExpandedRecursive_Internal(GameObject obj, bool expand)
    {
        yield return null; //If we're in full-screen and are just pausing editor this frame hierarchy window wouldn't exist yet. Waiting until next frame solves that problem
        foreach (var hierarchyWindow in GetHierarchyWindows())
        {
            UnityEditor_SceneHierarchyWindow_SetExpandedRecursive.Invoke(hierarchyWindow, new object[] { obj.GetInstanceID(), expand });
        }
    }

    private static void SetExpanded(GameObject obj, bool expand)
    {
        InitReflection_SetExpanded();
        EditorCoroutineUtility.StartCoroutineOwnerless(SetExpanded_Internal(obj, expand));
    }

    private static IEnumerator SetExpanded_Internal(GameObject obj, bool expand)
    {
        yield return null; //If we're in full-screen and are just pausing editor this frame hierarchy window wouldn't exist yet. Waiting until next frame solves that problem
        foreach (var hierarchyWindow in GetHierarchyWindows())
        {
            object sceneHierarchy = UnityEditor_SceneHierarchyWindow_SceneHierarchy.GetValue(hierarchyWindow);
            UnityEditor_SceneHierarchy_ExpandTreeViewItem.Invoke(sceneHierarchy, new object[] { obj.GetInstanceID(), expand });
        }
    }

    private static IList GetHierarchyWindows()
    {
        return UnityEditor_SceneHierarchyWindow_SceneHierarchyWindows.GetValue(null) as IList;
    }
#endif



    #region DrawLine
    //Similar to Debug.DrawLine, but lines are visible in play mode
    struct Line
    {
        public CommandBuffer CmdBuffer;
        public float EndTime;
        public Mesh CmdMesh;
    }
    private static List<Line> Lines = new List<Line>();
    private static Stack<(Mesh, CommandBuffer)> LinePool = new Stack<(Mesh, CommandBuffer)>();

    private readonly static Vector3[] LineVerts = new Vector3[2];
    private readonly static Color[] LineColors = new Color[2];
    private readonly static int[] LineIndices = new int[2] { 0, 1 };

    private static Material LineMaterial;

    public static void DrawLine(Vector3 a, Vector3 b, Color color, float duration)
    {
        Init();

        duration = Mathf.Max(duration, 0.01f);

        Mesh mesh;
        CommandBuffer cmd;
        if (LinePool.Count > 0)
        {
            (mesh, cmd) = LinePool.Pop();
        }
        else
        {
            mesh = new Mesh();
            mesh.name = "DbgLine";
            cmd = new CommandBuffer();
            cmd.DrawMesh(mesh, Matrix4x4.identity, LineMaterial);
        }

        LineVerts[0] = a;
        LineVerts[1] = b;
        color.a *= .5f;
        LineColors[0] = color;
        LineColors[1] = color;
        mesh.SetVertices(LineVerts);
        mesh.SetColors(LineColors);
        mesh.SetIndices(LineIndices, MeshTopology.Lines, 0);
        mesh.UploadMeshData(false);

        Lines.Add(new Line()
        {
            CmdBuffer = cmd,
            CmdMesh = mesh,
            EndTime = Time.time + duration
        });
    }

    public static void OnRenderPass(ScriptableRenderContext context)
    {
        for (int i = 0; i < Lines.Count; i++)
        {
            var line = Lines[i];
            context.ExecuteCommandBuffer(line.CmdBuffer);
            if (Time.time > line.EndTime)
            {
                Lines.RemoveAtSwapBack(i--);
                LinePool.Push((line.CmdMesh, line.CmdBuffer));
            }
        }
    }
    #endregion



    #region Raycast helpers
    public static FloatHexTile? FloatTileAtMousePosition()
    {
        var inputRay = MainSceneController.Shared.Camera.ScreenPointToRay(Input.mousePosition);
        if (!MainSceneController.Shared.Raycast(inputRay, out var hit))
        {
            return null;
        }
        return FloatHexTile.FromPosition(hit.HitPoint, Dimensions.CurrentDimensionId);
    }

    public static SmallHexTile? SmallTileAtMousePosition()
    {
        var inputRay = MainSceneController.Shared.Camera.ScreenPointToRay(Input.mousePosition);
        if (!MainSceneController.Shared.Raycast(inputRay, out var hit))
        {
            return null;
        }
        return SmallHexTile.FromPosition(hit.HitPoint, Dimensions.CurrentDimensionId);
    }

    public static LargeHexTile? LargeTileAtMousePosition()
    {
        var inputRay = MainSceneController.Shared.Camera.ScreenPointToRay(Input.mousePosition);
        if (!MainSceneController.Shared.Raycast(inputRay, out var hit))
        {
            return null;
        }
        return LargeHexTile.FromPosition(hit.HitPoint, Dimensions.CurrentDimensionId);
    }

    public static HexRaycastResult? RaycastAtMousePosition()
    {
        var inputRay = MainSceneController.Shared.Camera.ScreenPointToRay(Input.mousePosition);
        if (!MainSceneController.Shared.Raycast(inputRay, out var hit))
        {
            return null;
        }
        return hit;
    }
    #endregion



    private static uint DimensionOrDefault(uint dimension)
    {
        if (dimension == 0)
        {
            return Dimensions.CurrentDimension?.DimensionId ?? Dimensions.OVERWORLD;
        }
        return dimension;
    }

    private static void Init()
    {
        if (RootObject != null)
        {
            return;
        }

        RootObject = new GameObject("DbgObjects").transform;
        RootObject.gameObject.AddComponent<DbgRenderer>();
        GameObject.DontDestroyOnLoad(RootObject.gameObject);

        PoolRoot = new GameObject("DbgPool").transform;
        PoolRoot.parent = RootObject;
        PoolRoot.gameObject.SetActive(false);

        var config = Resources.Load<DebugConfigScriptableObject>("Tools/DebugConfig");
        ObjectMaterial = config.ObjectMaterial;
        SmallGridMaterial = config.SmallGridMaterial;
        LargeGridMaterial = config.LargeGridMaterial;
        LineMaterial = config.LineMaterial;
    }



    #region Objects
    #region DrawPrimitive
    public static int DrawPrimitive(PrimitiveType primitive, FloatHexTile tile, Vector3? scale = null, Color? color = null, float duration = -1f)
    {
        var y = TerrainChunks.PlayerSurfaceElevation(tile.ParentLargeTile) + 0.001f; //Add a bit to avoid z fighting
        var s = scale ?? Vector3.one;
        y += s.y / 2; //Ensure GameObject is on the surface
        var pos = tile.ToCenterPosition(y);
        return DrawPrimitive(primitive, pos, scale, color, duration);
    }

    public static int DrawPrimitive(PrimitiveType primitive, SmallHexTile tile, Vector3? scale = null, Color? color = null, float duration = -1f)
    {
        var y = TerrainChunks.PlayerSurfaceElevation(tile.ParentLargeTile) + 0.001f; //Add a bit to avoid z fighting
        var s = scale ?? Vector3.one;
        y += s.y / 2; //Ensure GameObject is on the surface
        var pos = tile.ToCenterPosition(y);
        return DrawPrimitive(primitive, pos, scale, color, duration);
    }

    public static int DrawPrimitive(PrimitiveType primitive, LargeHexTile tile, Vector3? scale = null, Color? color = null, float duration = -1f)
    {
        var y = TerrainChunks.PlayerSurfaceElevation(tile) + 0.001f; //Add a bit to avoid z fighting
        var s = scale ?? Vector3.one;
        y += s.y / 2; //Ensure GameObject is on the surface
        var pos = tile.ToCenterPosition(y);
        return DrawPrimitive(primitive, pos, scale, color, duration);
    }

    public static int DrawPrimitive(PrimitiveType primitive, Vector2 position, Vector3? scale = null, Color? color = null, float duration = -1f)
    {
        var y = TerrainChunks.PlayerSurfaceElevation(LargeHexTile.FromPosition(position, DimensionOrDefault(0))) + 0.001f; //Add a bit to avoid z fighting
        var s = scale ?? Vector3.one;
        y += s.y / 2; //Ensure GameObject is on the surface
        var pos = position.xyz(y);
        return DrawPrimitive(primitive, pos, scale, color, duration);
    }

    public static int DrawPrimitive(PrimitiveType primitive, Vector3 position, Vector3? scale = null, Color? color = null, float duration = -1f)
    {
        Init();
        var obj = GetPrimitiveObject(primitive);
        obj.position = position;
        obj.localScale = scale ?? Vector3.one;
        obj.GetComponent<MeshRenderer>().material.color = color ?? DefaultColor;

        return ScheduleObjectDespawn(obj, duration);
    }
    #endregion



    #region DrawMesh
    public static int DrawMesh(Mesh mesh, FloatHexTile tile, Vector3? scale = null, Color? color = null, float duration = -1f)
    {
        var y = TerrainChunks.PlayerSurfaceElevation(tile.ParentLargeTile) + 0.001f; //Add a bit to avoid z fighting
        var s = scale ?? Vector3.one;
        y += mesh.bounds.size.y * s.y / 2; //Ensure GameObject is on the surface
        var pos = tile.ToCenterPosition(y);
        return DrawMesh(mesh, pos, scale, color, duration);
    }

    public static int DrawMesh(Mesh mesh, SmallHexTile tile, Vector3? scale = null, Color? color = null, float duration = -1f)
    {
        var y = TerrainChunks.PlayerSurfaceElevation(tile.ParentLargeTile) + 0.001f; //Add a bit to avoid z fighting
        var s = scale ?? Vector3.one;
        y += mesh.bounds.size.y * s.y / 2; //Ensure GameObject is on the surface
        var pos = tile.ToCenterPosition(y);
        return DrawMesh(mesh, pos, scale, color, duration);
    }

    public static int DrawMesh(Mesh mesh, LargeHexTile tile, Vector3? scale = null, Color? color = null, float duration = -1f)
    {
        var y = TerrainChunks.PlayerSurfaceElevation(tile) + 0.001f; //Add a bit to avoid z fighting
        var s = scale ?? Vector3.one;
        y += mesh.bounds.size.y * s.y / 2; //Ensure GameObject is on the surface
        var pos = tile.ToCenterPosition(y);
        return DrawMesh(mesh, pos, scale, color, duration);
    }

    public static int DrawMesh(Mesh mesh, Vector2 position, Vector3? scale = null, Color? color = null, float duration = -1f)
    {
        var y = TerrainChunks.PlayerSurfaceElevation(LargeHexTile.FromPosition(position, DimensionOrDefault(0))) + 0.001f; //Add a bit to avoid z fighting
        var s = scale ?? Vector3.one;
        y += mesh.bounds.size.y * s.y / 2; //Ensure GameObject is on the surface
        var pos = position.xyz(y);
        return DrawMesh(mesh, pos, scale, color, duration);
    }

    public static int DrawMesh(Mesh mesh, Vector3 position, Vector3? scale = null, Color? color = null, float duration = -1f)
    {
        Init();
        var obj = GetGenericObject();
        obj.position = position;
        obj.localScale = scale ?? Vector3.one;
        obj.GetComponent<MeshFilter>().sharedMesh = mesh;
        obj.GetComponent<MeshRenderer>().material.color = color ?? DefaultColor;

        return ScheduleObjectDespawn(obj, duration);
    }
    #endregion



    public static void HideObject(int id)
    {
        if (id <= 0) //Ignore single-frame objects
        {
            return;
        }

        var arr = ActiveObjects.Where(a => a.Item1 == id).ToList(); //There can be 1 or 0 elements. Casting them to list allows us to not filter twice
        if (arr.Count > 0)
        {
            var kvp = arr[0];
            kvp.Item2.GetComponent<DbgObjectDisabler>().DespawnImmediate();
            ActiveObjects.Remove(kvp);
        }
    }



    #region Pool stuff
    private static int ObjectNameCounter = 1;
    private static int ObjectIdCounter = 1;
    private static LinkedList<(int, Transform)> ActiveObjects = new LinkedList<(int, Transform)>(); //Single-frame objects aren't added to this list
    private static Dictionary<PrimitiveType, Stack<Transform>> PrimitivePool = new Dictionary<PrimitiveType, Stack<Transform>>();
    private static Stack<Transform> GenericPool = new Stack<Transform>();
    private static Material ObjectMaterial;

    private static Transform RootObject;
    private static Transform PoolRoot;

    private static Transform LastObject;

    class DbgObjectDisabler : MonoBehaviour
    {
        public PrimitiveType? Primitive;
        public System.Action OnDespawn;

        private void OnDisable()
        {
            StopAllCoroutines();
        }

        public void StartDespawnCoroutine(float time, LinkedListNode<(int, Transform)> linkedListNode)
        {
            StartCoroutine(DespawnCoroutine(time, linkedListNode));
        }

        private IEnumerator DespawnCoroutine(float time, LinkedListNode<(int, Transform)> linkedListNode)
        {
            if (time < 0.01f)
            {
                yield return null;
                //Single-frame objects aren't added to ActiveObjects
            }
            else if (time == float.MaxValue)
            {
                yield break; //"Forever" objects are despawned manually
            }
            else
            {
                yield return new WaitForSeconds(time);
                ActiveObjects.Remove(linkedListNode);
            }

            DespawnImmediate();
        }

        public void DespawnImmediate()
        {
            if (Primitive.HasValue)
            {
                ReturnPrimitiveToPool(transform, Primitive.Value);
            }
            else
            {
                GetComponent<MeshFilter>().sharedMesh = null;
                ReturnGenericObjectToPool(transform);
            }
            OnDespawn?.Invoke();
            OnDespawn = null;
        }
    }

    class DbgRenderer : MonoBehaviour
    {
        //Debug objects are rendered manually after everything else. Otherwise water gets drawn on top of them
        //Optimize Don't create GameObjects - only store matrix, mesh and material somewhere
        private void OnEnable()
        {
            RenderPipelineManager.endCameraRendering += RenderPipelineManager_endCameraRendering;
        }

        private void OnDisable() //Need this for when you exit play mode
        {
            RenderPipelineManager.endCameraRendering -= RenderPipelineManager_endCameraRendering;
        }

        private void RenderPipelineManager_endCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (camera.name != "SceneCamera" &&  //Editor 'Scene' camera
                MainSceneController.Shared != null && //Will be null in 'Tool' scenes
                camera != MainSceneController.Shared.Camera)
            {
                return;
            }

            var t = RootObject;
            var cc = t.childCount;
            for (int i = 1; i < cc; i++) //First object is pool
            {
                var c = t.GetChild(i);
                c.GetComponent<MeshRenderer>().sharedMaterial.SetPass(0);
                Graphics.DrawMeshNow(c.GetComponent<MeshFilter>().sharedMesh, c.localToWorldMatrix);
            }
        }
    }

    private static int ScheduleObjectDespawn(Transform obj, float duration = -1f)
    {
        if (duration < 0f)
        {
            duration = DrawDuration;
        }
        int id = 0;
        LinkedListNode<(int, Transform)> listNode = null;
        if (duration > 0.01f) //Single-frame objects aren't added to ActiveObjects
        {
            id = ObjectIdCounter++;
            listNode = ActiveObjects.AddLast((id, obj));
        }
        obj.GetComponent<DbgObjectDisabler>().StartDespawnCoroutine(duration, listNode);
        return id;
    }

    private static Transform GetPrimitiveObject(PrimitiveType primitive)
    {
        Transform transform;
        if (PrimitivePool.TryGetValue(primitive, out var stack) && stack.Count > 0)
        {
            transform = stack.Pop();
        }
        else
        {
            var go = GameObject.CreatePrimitive(primitive);
            go.name = $"Dbg{primitive}{ObjectNameCounter++}";
            var disabler = go.AddComponent<DbgObjectDisabler>();
            disabler.Primitive = primitive;
            var mr = go.GetComponent<MeshRenderer>();
            mr.material = ObjectMaterial;
            mr.enabled = false; //These objects are rendered manually
            transform = go.transform;
        }
        transform.parent = RootObject;
        LastObject = transform;
        return transform;
    }

    private static Transform GetGenericObject()
    {
        Transform transform;
        if (GenericPool.Count > 0)
        {
            transform = GenericPool.Pop();
            transform.GetComponent<MeshRenderer>().material = ObjectMaterial;
        }
        else
        {
            var go = new GameObject($"DbgGeneric{ObjectNameCounter++}");
            go.AddComponent<DbgObjectDisabler>();
            go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.material = ObjectMaterial;
            mr.enabled = false; //These objects are rendered manually
            transform = go.transform;
        }
        transform.parent = RootObject;
        LastObject = transform;
        return transform;
    }

    private static void ReturnPrimitiveToPool(Transform o, PrimitiveType t)
    {
        o.parent = PoolRoot;
        if (!PrimitivePool.TryGetValue(t, out var stack))
        {
            stack = new Stack<Transform>();
            PrimitivePool.Add(t, stack);
        }
        stack.Push(o);
    }

    private static void ReturnGenericObjectToPool(Transform o)
    {
        o.parent = PoolRoot;
        o.GetComponent<MeshFilter>().sharedMesh = null;
        GenericPool.Push(o);
    }
    #endregion
    #endregion



    #region Grid rendering
    public enum GridMeshOptions
    {
        Off,
        AroundPlayer,
        Everywhere
    }

    public enum ObjectVisibilityOptions //TODO
    {
        Invisible,
        SceneViewOnly,
        InWorld,
    }



    #region LargeGrid
    private const float LARGE_TILE_SCALE = 0.90f; //This needs to be const, otherwise it becomes more difficult to cache meshes
    private static Dictionary<uint, Mesh> LargeGridsWithRadiusCache = new Dictionary<uint, Mesh>();
    private static Dictionary<uint, Mesh> LargeGridOutlinessWithRadiusCache = new Dictionary<uint, Mesh>();
    private static Material LargeGridMaterial;
    private static GridMeshOptions largeGridMesh;
    private static ObjectVisibilityOptions largeGridVisibility;
    public static GridMeshOptions LargeGridMesh
    {
        get => largeGridMesh;
        set
        {
            largeGridMesh = value;
        }
    }
    public static ObjectVisibilityOptions LargeGridVisibility
    {
        get => largeGridVisibility;
        set
        {
            largeGridVisibility = value;
        }
    }

    public static int DrawLargeGrid(LargeHexTile center, uint radius, Color? color = null, float duration = -1f)
    {
        var mesh = GetLargeGridWithRadius(radius);
        var id = DrawMesh(mesh, center, Vector3.one, color, duration);
        var mr = LastObject.GetComponent<MeshRenderer>();
        mr.material = LargeGridMaterial;
        mr.material.color = color ?? DefaultColor;
        return id;
    }

    public static int DrawLargeGridUncached(List<LargeHexTile> tiles, Color? color = null, float duration = -1f)
    {
        if (tiles == null || tiles.Count == 0)
        {
            return 0;
        }
        var mesh = GenerateMeshForFootprint(tiles.Select(a => a.ToCenterPosition()).ToList(), HexMetrics.TerrainInnerRadius, HexMetrics.TerrainOuterRadius, LARGE_TILE_SCALE);
        var id = DrawMesh(mesh, Vector3.zero, Vector3.one, color, duration);
        var obj = LastObject;
        var mr = obj.GetComponent<MeshRenderer>();
        mr.material = LargeGridMaterial;
        mr.material.color = color ?? DefaultColor;
        obj.GetComponent<DbgObjectDisabler>().OnDespawn = () => GameObject.Destroy(mesh); //Clear mesh from memory
        return id;
    }

    public static int DrawLargeGridOutline(LargeHexTile center, uint radius, Color? color = null, float duration = -1f)
    {
        var mesh = GetLargeGridOutlineWithRadius(radius);
        var id = DrawMesh(mesh, center, Vector3.one, color, duration);
        var mr = LastObject.GetComponent<MeshRenderer>();
        mr.material = LargeGridMaterial;
        mr.material.color = color ?? DefaultColor;
        return id;
    }



    private static Mesh GetLargeGridWithRadius(uint radius)
    {
        if (LargeGridsWithRadiusCache.TryGetValue(radius, out var mesh))
        {
            return mesh;
        }

        var center = new LargeHexTile(new HexCoordinates((int)radius * 2, (int)radius * 2, 0)); //Avoid negative tiles just in case
        var centerCoord = center.ToCenterPosition();
        var footprint = center.CoordinatesInRadius((int)radius).Select(a => a.ToCenterPosition() - centerCoord).ToList();

        mesh = GenerateMeshForFootprint(footprint, HexMetrics.TerrainInnerRadius, HexMetrics.TerrainOuterRadius, LARGE_TILE_SCALE);
        LargeGridsWithRadiusCache.Add(radius, mesh);
        return mesh;
    }

    private static Mesh GetLargeGridOutlineWithRadius(uint radius)
    {
        if (LargeGridOutlinessWithRadiusCache.TryGetValue(radius, out var mesh))
        {
            return mesh;
        }

        var center = new LargeHexTile(new HexCoordinates((int)radius * 2, (int)radius * 2, 0)); //Avoid negative tiles just in case
        var centerCoord = center.ToCenterPosition();
        var footprint = center.CoordinatesInRadius((int)radius).Select(a => a.ToCenterPosition() - centerCoord).ToList();

        mesh = GenerateOutlineMeshForFootprint(footprint, HexMetrics.TerrainInnerRadius, HexMetrics.TerrainOuterRadius, .99f);
        LargeGridOutlinessWithRadiusCache.Add(radius, mesh);
        return mesh;
    }
    #endregion



    #region SmallGrid
    private const float SMALL_TILE_SCALE = 0.85f; //This needs to be const, otherwise it becomes more difficult to cache meshes
    private static Dictionary<uint, Mesh> SmallGridsWithRadiusCache = new Dictionary<uint, Mesh>();
    private static Dictionary<uint, Mesh> SmallGridOutlinessWithRadiusCache = new Dictionary<uint, Mesh>();
    private static Material SmallGridMaterial;
    private static GridMeshOptions smallGridMesh;
    private static ObjectVisibilityOptions smallGridVisibility;
    public static GridMeshOptions SmallGridMesh
    {
        get => smallGridMesh;
        set
        {
            smallGridMesh = value;
        }
    }
    public static ObjectVisibilityOptions SmallGridVisibility
    {
        get => smallGridVisibility;
        set
        {
            smallGridVisibility = value;
        }
    }

    public static int DrawSmallGrid(SmallHexTile center, uint radius, Color? color = null, float duration = -1f)
    {
        var mesh = GetSmallGridWithRadius(radius);
        var id = DrawMesh(mesh, center, Vector3.one, color, duration);
        var mr = LastObject.GetComponent<MeshRenderer>();
        mr.material = SmallGridMaterial;
        mr.material.color = color ?? DefaultColor;
        return id;
    }

    public static int DrawSmallGridUncached(List<SmallHexTile> tiles, Color? color = null, float duration = -1f)
    {
        if (tiles == null || tiles.Count == 0)
        {
            return 0;
        }
        var mesh = GenerateMeshForFootprint(tiles.Select(a => a.ToCenterPosition()).ToList(), HexMetrics.InnerRadius, HexMetrics.OuterRadius, SMALL_TILE_SCALE);
        var id = DrawMesh(mesh, Vector3.zero, Vector3.one, color, duration);
        var obj = LastObject;
        var mr = obj.GetComponent<MeshRenderer>();
        mr.material = SmallGridMaterial;
        mr.material.color = color ?? DefaultColor;
        obj.GetComponent<DbgObjectDisabler>().OnDespawn = () => GameObject.Destroy(mesh); //Clear mesh from memory
        return id;
    }

    public static int DrawSmallGridOutline(SmallHexTile center, uint radius, Color? color = null, float duration = -1f)
    {
        var mesh = GetSmallGridOutlineWithRadius(radius);
        var id = DrawMesh(mesh, center, Vector3.one, color, duration);
        var mr = LastObject.GetComponent<MeshRenderer>();
        mr.material = SmallGridMaterial;
        mr.material.color = color ?? DefaultColor;
        return id;
    }



    private static Mesh GetSmallGridWithRadius(uint radius)
    {
        if (SmallGridsWithRadiusCache.TryGetValue(radius, out var mesh))
        {
            return mesh;
        }

        var center = new SmallHexTile((int)radius * 2, (int)radius * 2, 0); //Avoid negative tiles just in case
        var centerCoord = center.ToCenterPosition();
        var footprint = SmallHexTile.CoordinatesInRadius(center, (int)radius).Select(a => a.ToCenterPosition() - centerCoord).ToList();

        mesh = GenerateMeshForFootprint(footprint, HexMetrics.InnerRadius, HexMetrics.OuterRadius, SMALL_TILE_SCALE);
        SmallGridsWithRadiusCache.Add(radius, mesh);
        return mesh;
    }

    private static Mesh GetSmallGridOutlineWithRadius(uint radius)
    {
        if (SmallGridOutlinessWithRadiusCache.TryGetValue(radius, out var mesh))
        {
            return mesh;
        }

        var center = new SmallHexTile((int)radius * 2, (int)radius * 2, 0); //Avoid negative tiles just in case
        var centerCoord = center.ToCenterPosition();
        var footprint = SmallHexTile.CoordinatesInRadius(center, (int)radius).Select(a => a.ToCenterPosition() - centerCoord).ToList();

        mesh = GenerateOutlineMeshForFootprint(footprint, HexMetrics.InnerRadius, HexMetrics.OuterRadius, .99f);
        SmallGridOutlinessWithRadiusCache.Add(radius, mesh);
        return mesh;
    }
    #endregion



    private static Mesh GenerateMeshForFootprint(List<Vector3> tileCenters, float tileInnerRadius, float tileOuterRadius, float scale)
    {
        tileInnerRadius *= scale;
        tileOuterRadius *= scale;

        var tileCount = tileCenters.Count;
        Vector3[] verts = new Vector3[tileCount * 6];
        int[] indices = new int[tileCount * 12];
        var vertMultipliers = HexMetrics.VertPointyDirectionMultipliers2D;
        for (int i = 0; i < tileCount; i++)
        {
            var tilePos = tileCenters[i];

            for (int j = 0; j < 6; j++)
            {
                var vertMul = vertMultipliers[j];
                verts[i * 6 + j] = tilePos + new Vector3(vertMul.x * tileInnerRadius, 0, vertMul.y * tileOuterRadius);
            }

            var firstVert = i * 6;
            indices[i * 12 + 0] = firstVert + 0;
            indices[i * 12 + 1] = firstVert + 4;
            indices[i * 12 + 2] = firstVert + 5;
            indices[i * 12 + 3] = firstVert + 0;
            indices[i * 12 + 4] = firstVert + 3;
            indices[i * 12 + 5] = firstVert + 4;
            indices[i * 12 + 6] = firstVert + 0;
            indices[i * 12 + 7] = firstVert + 1;
            indices[i * 12 + 8] = firstVert + 3;
            indices[i * 12 + 9] = firstVert + 1;
            indices[i * 12 + 10] = firstVert + 2;
            indices[i * 12 + 11] = firstVert + 3;
        }

        var mesh = new Mesh();
        mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetIndices(indices, MeshTopology.Triangles, 0);
        mesh.RecalculateBounds();
        mesh.Optimize();
        mesh.UploadMeshData(true);
        return mesh;
    }

    private static Mesh GenerateOutlineMeshForFootprint(List<Vector3> tileCenters, float tileInnerRadius, float tileOuterRadius, float scale)
    {
        tileInnerRadius *= scale;
        tileOuterRadius *= scale;

        var tileCount = tileCenters.Count;
        Vector3[] verts = new Vector3[tileCount * 6];
        int[] indices = new int[tileCount * 12];
        var vertMultipliers = HexMetrics.VertPointyDirectionMultipliers2D;
        for (int i = 0; i < tileCount; i++)
        {
            var tilePos = tileCenters[i];

            for (int j = 0; j < 6; j++)
            {
                var vertMul = vertMultipliers[j];
                verts[i * 6 + j] = tilePos + new Vector3(vertMul.x * tileInnerRadius, 0, vertMul.y * tileOuterRadius);
            }

            var firstVert = i * 6;
            indices[i * 12 + 0] = firstVert + 0;
            indices[i * 12 + 1] = firstVert + 1;
            indices[i * 12 + 2] = firstVert + 1;
            indices[i * 12 + 3] = firstVert + 2;
            indices[i * 12 + 4] = firstVert + 2;
            indices[i * 12 + 5] = firstVert + 3;
            indices[i * 12 + 6] = firstVert + 3;
            indices[i * 12 + 7] = firstVert + 4;
            indices[i * 12 + 8] = firstVert + 4;
            indices[i * 12 + 9] = firstVert + 5;
            indices[i * 12 + 10] = firstVert + 5;
            indices[i * 12 + 11] = firstVert + 0;
        }

        var mesh = new Mesh();
        mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetIndices(indices, MeshTopology.Lines, 0);
        mesh.RecalculateBounds();
        mesh.Optimize();
        mesh.UploadMeshData(true);
        return mesh;
    }
    #endregion
}