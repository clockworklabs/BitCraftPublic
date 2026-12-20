// MeshIslandFloodSelectTool.cs
// Requires Unity FBX Exporter package: com.unity.formats.fbx

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor.Formats.Fbx.Exporter;
#endif

public class MeshIslandFloodSelectToolMakDungeon : EditorWindow
{
    private bool isSelectionModeActive;
    private GameObject selectedObject;

    private MeshFilter targetMeshFilter;
    private MeshRenderer targetMeshRenderer;
    private SkinnedMeshRenderer targetSkinnedMeshRenderer;

    private readonly HashSet<int> selectedTriangleIndices = new HashSet<int>();
    private readonly HashSet<int> selectedVertexIndices = new HashSet<int>();

    private static MethodInfo intersectRayMeshMethod;

    private enum FloodConnectivity
    {
        SharedVertexIndices,
        SelectLinked,
        NearbyVertexPositions
    }

    private FloodConnectivity floodConnectivity = FloodConnectivity.SharedVertexIndices;
    private float connectionTolerance = 0.001f;
    private bool setOriginToGeometry = true;
    private bool deleteUnusedMaterialSlots = true;
    private bool preserveSkinning = true;
    private bool includeInactiveChildren = true;
    private bool selectSameMaterialOnClick = false;
    private int lastClickedTriangleIndex = -1;

    [MenuItem("Tools/Mesh Island Flood Picker")]
    public static void ShowWindow()
    {
        GetWindow<MeshIslandFloodSelectTool>("Mesh Island Picker");
    }

    private void OnEnable()
    {
        SceneView.duringSceneGui += OnSceneGUI;
        InitializeReflection();
        RefreshTargetFromSelection();
    }

    private void OnDisable()
    {
        CancelBox();
        SceneView.duringSceneGui -= OnSceneGUI;
    }

    private void InitializeReflection()
    {
        if (intersectRayMeshMethod != null)
            return;

        intersectRayMeshMethod = typeof(HandleUtility).GetMethod(
            "IntersectRayMesh",
            BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public,
            null,
            new[] { typeof(Ray), typeof(Mesh), typeof(Matrix4x4), typeof(RaycastHit).MakeByRefType() },
            null
        );

        if (intersectRayMeshMethod == null)
        {
            // Fallback for Unity versions where exact overload lookup fails.
            foreach (MethodInfo method in typeof(HandleUtility).GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public))
            {
                if (method.Name != "IntersectRayMesh")
                    continue;

                ParameterInfo[] parameters = method.GetParameters();
                if (parameters.Length == 4 &&
                    parameters[0].ParameterType == typeof(Ray) &&
                    parameters[1].ParameterType == typeof(Mesh) &&
                    parameters[2].ParameterType == typeof(Matrix4x4))
                {
                    intersectRayMeshMethod = method;
                    break;
                }
            }
        }

        if (intersectRayMeshMethod == null)
            Debug.LogError("[Mesh Island Tool] Could not bind HandleUtility.IntersectRayMesh.");
    }

    private void RefreshTargetFromSelection()
    {
        selectedObject = Selection.activeGameObject;

        targetMeshFilter = null;
        targetMeshRenderer = null;
        targetSkinnedMeshRenderer = null;

        if (selectedObject == null)
            return;

        targetSkinnedMeshRenderer = selectedObject.GetComponent<SkinnedMeshRenderer>();
        if (targetSkinnedMeshRenderer == null)
            targetSkinnedMeshRenderer = selectedObject.GetComponentInChildren<SkinnedMeshRenderer>(includeInactiveChildren);

        if (targetSkinnedMeshRenderer != null && targetSkinnedMeshRenderer.sharedMesh != null)
            return;

        targetSkinnedMeshRenderer = null;

        targetMeshFilter = selectedObject.GetComponent<MeshFilter>();
        if (targetMeshFilter == null)
            targetMeshFilter = selectedObject.GetComponentInChildren<MeshFilter>(includeInactiveChildren);

        if (targetMeshFilter != null && targetMeshFilter.sharedMesh != null)
        {
            targetMeshRenderer = targetMeshFilter.GetComponent<MeshRenderer>();
            return;
        }

        targetMeshFilter = null;
        targetMeshRenderer = null;
    }

    private Mesh GetTargetMesh()
    {
        if (targetSkinnedMeshRenderer != null && targetSkinnedMeshRenderer.sharedMesh != null)
            return targetSkinnedMeshRenderer.sharedMesh;

        if (targetMeshFilter != null && targetMeshFilter.sharedMesh != null)
            return targetMeshFilter.sharedMesh;

        return null;
    }

    private Transform GetTargetTransform()
    {
        if (targetSkinnedMeshRenderer != null)
            return targetSkinnedMeshRenderer.transform;

        if (targetMeshFilter != null)
            return targetMeshFilter.transform;

        return null;
    }

    private Renderer GetTargetRenderer()
    {
        if (targetSkinnedMeshRenderer != null)
            return targetSkinnedMeshRenderer;

        if (targetMeshRenderer != null)
            return targetMeshRenderer;

        return null;
    }

    private Material[] GetSourceMaterials()
    {
        Renderer renderer = GetTargetRenderer();
        return renderer != null ? renderer.sharedMaterials : Array.Empty<Material>();
    }

    private bool InvokeIntersectRayMesh(Ray ray, Mesh mesh, Matrix4x4 localToWorld, out RaycastHit hit)
    {
        hit = default;

        if (intersectRayMeshMethod == null)
            return false;

        object[] parameters = { ray, mesh, localToWorld, null };
        object invokeResult = intersectRayMeshMethod.Invoke(null, parameters);

        bool result = invokeResult is bool boolResult && boolResult;
        if (!result)
            return false;

        if (parameters[3] is RaycastHit raycastHit)
        {
            hit = raycastHit;
            return true;
        }

        return false;
    }

    private void OnGUI()
    {
        GUILayout.Label("Mesh Island Flood Select Tool", EditorStyles.boldLabel);

        GameObject currentSelection = Selection.activeGameObject;
        if (currentSelection != selectedObject || GetTargetMesh() == null)
        {
            RefreshTargetFromSelection();
            ClearSelection();
        }

        EditorGUILayout.Space();
        GUILayout.Label("Target", EditorStyles.boldLabel);

        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.ObjectField("Selected Object", selectedObject, typeof(GameObject), true);
            if (GUILayout.Button("Refresh", GUILayout.Width(80)))
            {
                RefreshTargetFromSelection();
                ClearSelection();
                SceneView.RepaintAll();
            }
        }

        includeInactiveChildren = EditorGUILayout.Toggle("Search Inactive Children", includeInactiveChildren);

        Mesh targetMesh = GetTargetMesh();
        Transform targetTransform = GetTargetTransform();

        if (targetMesh == null || targetTransform == null)
        {
            EditorGUILayout.HelpBox(
                "Select a GameObject that has a MeshFilter or SkinnedMeshRenderer on itself or a child object. Click Refresh if you changed hierarchy/components.",
                MessageType.Warning
            );
            return;
        }

        if (intersectRayMeshMethod == null)
        {
            EditorGUILayout.HelpBox("Unable to bind Unity's internal mesh raycast function.", MessageType.Error);
            return;
        }

        EditorGUILayout.LabelField("Detected Mesh", targetMesh.name);
        EditorGUILayout.LabelField("Detected Renderer", targetSkinnedMeshRenderer != null ? "SkinnedMeshRenderer" : "MeshFilter + MeshRenderer");
        EditorGUILayout.LabelField("Renderer Object", targetTransform.name);

        EditorGUILayout.Space();
        GUILayout.Label("Selection", EditorStyles.boldLabel);

        EditorGUILayout.HelpBox("Left-drag: X-ray box select by triangle centers. Shift-drag: add. Ctrl/Cmd-drag: subtract. Escape: cancel. Click: fill island. Alt: navigate.", MessageType.Info);

        floodConnectivity = (FloodConnectivity)EditorGUILayout.EnumPopup("Flood Connectivity", floodConnectivity);
        if (floodConnectivity == FloodConnectivity.NearbyVertexPositions)
            connectionTolerance = EditorGUILayout.Slider("Gap Bridge Distance (mesh units)", connectionTolerance, 0.00001f, 0.05f);
        selectSameMaterialOnClick = EditorGUILayout.Toggle("Click Selects Same Material", selectSameMaterialOnClick);

        GUI.backgroundColor = isSelectionModeActive ? Color.green : Color.white;
        if (GUILayout.Button(isSelectionModeActive ? "Island Fill Tool: ACTIVE" : "Island Fill Tool: INACTIVE", GUILayout.Height(32)))
        {
            CancelBox();
            isSelectionModeActive = !isSelectionModeActive;
            SceneView.RepaintAll();
        }
        GUI.backgroundColor = Color.white;

        EditorGUILayout.HelpBox(
            floodConnectivity == FloodConnectivity.SharedVertexIndices
                ? "Connected Vertices Only: follows shared mesh vertex indices. UV seams and hard edges with split indices can stop selection. Shift-click to add."
                : floodConnectivity == FloodConnectivity.SelectLinked
                    ? "Select Linked: follows attached faces through shared vertex positions, including duplicate vertices along UV and hard-normal seams. Does not bridge small gaps, but meshes touching at exactly identical positions may be treated as linked. Shift-click to add."
                    : "Nearby Vertex Positions: bridges vertices closer than the specified distance, possibly selecting neighboring loose pieces. Shift-click to add.",
            MessageType.Info);
        if (selectSameMaterialOnClick)
            EditorGUILayout.HelpBox("Same Material click mode overrides connectivity and selects matching material triangles throughout the mesh.", MessageType.Warning);

        EditorGUILayout.LabelField("Selected Triangles", selectedTriangleIndices.Count.ToString());

        EditorGUILayout.Space();
        GUILayout.Label("Export", EditorStyles.boldLabel);

        setOriginToGeometry = EditorGUILayout.Toggle("Set Origin To Geometry", setOriginToGeometry);
        deleteUnusedMaterialSlots = EditorGUILayout.Toggle("Delete Unused Material Slots", deleteUnusedMaterialSlots);

        using (new EditorGUI.DisabledScope(targetSkinnedMeshRenderer == null))
        {
            preserveSkinning = EditorGUILayout.Toggle("Preserve Skinning", preserveSkinning);
        }

        if (targetSkinnedMeshRenderer != null && preserveSkinning && setOriginToGeometry)
        {
            EditorGUILayout.HelpBox(
                "Set Origin To Geometry is ignored for preserved skinned exports so bone weights and bind poses remain valid.",
                MessageType.Info
            );
        }

        if (selectedTriangleIndices.Count > 0)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Add All Sharing Selected Materials"))
                {
                    SelectAllTrianglesSharingCurrentSelectionMaterials(targetMesh, false);
                    SceneView.RepaintAll();
                }

                if (GUILayout.Button("Replace With Matching Materials"))
                {
                    SelectAllTrianglesSharingCurrentSelectionMaterials(targetMesh, true);
                    SceneView.RepaintAll();
                }
            }

            if (GUILayout.Button("Clear Picker Selection"))
            {
                ClearSelection();
                SceneView.RepaintAll();
            }

            if (GUILayout.Button("Extract Selected Islands to FBX & Prefab", GUILayout.Height(32)))
                ExtractAndSaveIsland();
        }
    }

    private bool pointerDown;
    private bool draggingBox;
    private Vector2 boxStart, boxEnd;
    private bool appendBox, subtractBox;
    private int boxControl;
    private SceneView boxView;

    private void CancelBox()
    {
        if (boxControl != 0 && GUIUtility.hotControl == boxControl)
            GUIUtility.hotControl = 0;
        pointerDown = draggingBox = false;
        boxView = null;
        boxControl = 0;
    }

    private Rect SelectionBox()
    {
        return Rect.MinMaxRect(Mathf.Min(boxStart.x, boxEnd.x), Mathf.Min(boxStart.y, boxEnd.y),
            Mathf.Max(boxStart.x, boxEnd.x), Mathf.Max(boxStart.y, boxEnd.y));
    }

    private void OnSceneGUI(SceneView sceneView)
    {
        if (Selection.activeGameObject != selectedObject)
        {
            CancelBox();
            RefreshTargetFromSelection();
            ClearSelection();
        }
        Mesh mesh = GetTargetMesh();
        Transform target = GetTargetTransform();
        if (!isSelectionModeActive || mesh == null || target == null)
        {
            CancelBox();
            DrawSelectedTriangles();
            return;
        }
        Event e = Event.current;
        int control = GUIUtility.GetControlID(FocusType.Passive);
        if (e.type == EventType.Layout && !e.alt)
            HandleUtility.AddDefaultControl(control);
        if (pointerDown && boxView == sceneView &&
            ((e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) ||
             e.type == EventType.Ignore || GUIUtility.hotControl != boxControl))
        {
            CancelBox();
            if (e.type == EventType.KeyDown) e.Use();
            sceneView.Repaint();
        }
        if (e.type == EventType.MouseDown && e.button == 0 && !e.alt &&
            GUIUtility.hotControl == 0 && HandleUtility.nearestControl == control)
        {
            pointerDown = true;
            draggingBox = false;
            boxStart = boxEnd = e.mousePosition;
            appendBox = e.shift;
            subtractBox = e.control || e.command;
            boxView = sceneView;
            boxControl = control;
            GUIUtility.hotControl = control;
            e.Use();
        }
        else if (pointerDown && boxView == sceneView && GUIUtility.hotControl == boxControl)
        {
            if (e.type == EventType.MouseDrag && e.button == 0)
            {
                boxEnd = e.mousePosition;
                draggingBox |= (boxEnd - boxStart).sqrMagnitude >= 16f;
                e.Use();
                sceneView.Repaint();
            }
            else if (e.type == EventType.MouseUp && e.button == 0)
            {
                boxEnd = e.mousePosition;
                if (draggingBox)
                    SelectScreenBox(mesh, target, sceneView.camera);
                else if (InvokeIntersectRayMesh(HandleUtility.GUIPointToWorldRay(boxStart), mesh,
                    target.localToWorldMatrix, out RaycastHit hit))
                {
                    lastClickedTriangleIndex = hit.triangleIndex;
                    if (selectSameMaterialOnClick)
                        SelectAllTrianglesSharingClickedMaterial(mesh, hit.triangleIndex, appendBox);
                    else
                        FloodFillIsland(mesh, hit.triangleIndex, appendBox);
                }
                CancelBox();
                e.Use();
                Repaint();
                SceneView.RepaintAll();
            }
        }
        DrawSelectedTriangles();
        if (draggingBox && boxView == sceneView && e.type == EventType.Repaint)
        {
            Handles.BeginGUI();
            Rect r = SelectionBox();
            Color c = subtractBox ? new Color(1f, 0.3f, 0.2f) : new Color(0.2f, 0.75f, 1f);
            EditorGUI.DrawRect(r, new Color(c.r, c.g, c.b, 0.12f));
            EditorGUI.DrawRect(new Rect(r.xMin, r.yMin, r.width, 1f), c);
            EditorGUI.DrawRect(new Rect(r.xMin, r.yMax - 1f, r.width, 1f), c);
            EditorGUI.DrawRect(new Rect(r.xMin, r.yMin, 1f, r.height), c);
            EditorGUI.DrawRect(new Rect(r.xMax - 1f, r.yMin, 1f, r.height), c);
            Handles.EndGUI();
        }
    }

    private void SelectScreenBox(Mesh mesh, Transform target, Camera camera)
    {
        if (camera == null) return;
        Mesh baked = null;
        try
        {
            Mesh projectionMesh = mesh;
            if (targetSkinnedMeshRenderer != null)
            {
                baked = new Mesh();
                targetSkinnedMeshRenderer.BakeMesh(baked);
                projectionMesh = baked;
            }
            Vector3[] vertices = projectionMesh.vertices;
            int[] triangles = mesh.triangles;
            Rect box = SelectionBox();
            if (!appendBox && !subtractBox) ClearSelection();
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 center = (vertices[triangles[i]] + vertices[triangles[i + 1]] + vertices[triangles[i + 2]]) / 3f;
                Vector3 world = target.TransformPoint(center);
                float depth = camera.WorldToViewportPoint(world).z;
                if (depth < camera.nearClipPlane || depth > camera.farClipPlane ||
                    !box.Contains(HandleUtility.WorldToGUIPoint(world))) continue;
                // No occlusion or facing test: select through the entire mesh.
                if (subtractBox) selectedTriangleIndices.Remove(i / 3);
                else selectedTriangleIndices.Add(i / 3);
            }
            selectedVertexIndices.Clear();
            foreach (int triangle in selectedTriangleIndices)
            {
                int i = triangle * 3;
                selectedVertexIndices.Add(triangles[i]);
                selectedVertexIndices.Add(triangles[i + 1]);
                selectedVertexIndices.Add(triangles[i + 2]);
            }
        }
        finally
        {
            if (baked != null) DestroyImmediate(baked);
        }
    }


    private void DrawSelectedTriangles()
    {
        Mesh mesh = GetTargetMesh();
        Transform targetTransform = GetTargetTransform();

        if (selectedTriangleIndices.Count == 0 || mesh == null || targetTransform == null)
            return;

        Vector3[] vertices = mesh.vertices;
        int[] triangles = mesh.triangles;

        var previousZTest = Handles.zTest;
        Handles.zTest = UnityEngine.Rendering.CompareFunction.Always;
        Handles.color = new Color(0f, 1f, 0f, 0.35f);
        Handles.matrix = targetTransform.localToWorldMatrix;

        foreach (int triIndex in selectedTriangleIndices)
        {
            int baseIdx = triIndex * 3;
            if (baseIdx + 2 >= triangles.Length)
                continue;

            Handles.DrawAAConvexPolygon(
                vertices[triangles[baseIdx]],
                vertices[triangles[baseIdx + 1]],
                vertices[triangles[baseIdx + 2]]
            );
        }

        Handles.matrix = Matrix4x4.identity;
        Handles.zTest = previousZTest;
    }

    private struct SpatialKey : IEquatable<SpatialKey>
    {
        public int x;
        public int y;
        public int z;

        public SpatialKey(Vector3 position, float cellSize)
        {
            float safeSize = Mathf.Max(cellSize, 0.00001f);
            x = Mathf.FloorToInt(position.x / safeSize);
            y = Mathf.FloorToInt(position.y / safeSize);
            z = Mathf.FloorToInt(position.z / safeSize);
        }

        public bool Equals(SpatialKey other)
        {
            return x == other.x && y == other.y && z == other.z;
        }

        public override bool Equals(object obj)
        {
            return obj is SpatialKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + x;
                hash = hash * 31 + y;
                hash = hash * 31 + z;
                return hash;
            }
        }
    }

    // Blender-style loose part isolation for actual shared vertex INDEX topology.
    // Deliberately does not weld vertices by location: touching/overlapping geometry
    // must remain separate unless its triangles reference the same vertex indices.
    private void FloodFillConnectedVertices(Mesh mesh, int startingTriangleIndex, bool appendToSelection)
    {
        int[] triangles = mesh.triangles;
        int triangleCount = triangles.Length / 3;
        if (startingTriangleIndex < 0 || startingTriangleIndex >= triangleCount)
            return;

        if (!appendToSelection)
            ClearSelection();
        if (selectedTriangleIndices.Contains(startingTriangleIndex))
            return;

        // Build a vertex-index -> triangle adjacency table once per click.
        Dictionary<int, List<int>> trianglesByVertex = new Dictionary<int, List<int>>();
        for (int triangleIndex = 0; triangleIndex < triangleCount; triangleIndex++)
        {
            int start = triangleIndex * 3;
            for (int corner = 0; corner < 3; corner++)
            {
                int vertexIndex = triangles[start + corner];
                if (!trianglesByVertex.TryGetValue(vertexIndex, out List<int> sharingTriangles))
                {
                    sharingTriangles = new List<int>();
                    trianglesByVertex.Add(vertexIndex, sharingTriangles);
                }
                sharingTriangles.Add(triangleIndex);
            }
        }

        Queue<int> pending = new Queue<int>();
        pending.Enqueue(startingTriangleIndex);
        selectedTriangleIndices.Add(startingTriangleIndex);

        while (pending.Count > 0)
        {
            int current = pending.Dequeue();
            int start = current * 3;
            for (int corner = 0; corner < 3; corner++)
            {
                int vertexIndex = triangles[start + corner];
                selectedVertexIndices.Add(vertexIndex);
                foreach (int neighbor in trianglesByVertex[vertexIndex])
                {
                    if (selectedTriangleIndices.Add(neighbor))
                        pending.Enqueue(neighbor);
                }
            }
        }
    }

    // Linked faces by coincident vertex positions. Imported meshes often duplicate
    // vertex indices at UV seams, hard normals, and material borders. Linking by
    // exact coordinate reconnects these splits without bridging nearby gaps.
    private void FloodFillLinked(Mesh mesh, int startingTriangleIndex, bool appendToSelection)
    {
        int[] triangles = mesh.triangles;
        Vector3[] vertices = mesh.vertices;
        int triangleCount = triangles.Length / 3;
        if (startingTriangleIndex < 0 || startingTriangleIndex >= triangleCount)
            return;

        if (!appendToSelection)
            ClearSelection();
        if (selectedTriangleIndices.Contains(startingTriangleIndex))
            return;

        Dictionary<Vector3, List<int>> trianglesByPosition = new Dictionary<Vector3, List<int>>();
        for (int triangleIndex = 0; triangleIndex < triangleCount; triangleIndex++)
        {
            int start = triangleIndex * 3;
            for (int corner = 0; corner < 3; corner++)
            {
                Vector3 position = vertices[triangles[start + corner]];
                if (!trianglesByPosition.TryGetValue(position, out List<int> sharingTriangles))
                {
                    sharingTriangles = new List<int>();
                    trianglesByPosition.Add(position, sharingTriangles);
                }
                sharingTriangles.Add(triangleIndex);
            }
        }

        Queue<int> pending = new Queue<int>();
        pending.Enqueue(startingTriangleIndex);
        selectedTriangleIndices.Add(startingTriangleIndex);

        while (pending.Count > 0)
        {
            int current = pending.Dequeue();
            int start = current * 3;
            for (int corner = 0; corner < 3; corner++)
            {
                int vertexIndex = triangles[start + corner];
                selectedVertexIndices.Add(vertexIndex);
                foreach (int neighbor in trianglesByPosition[vertices[vertexIndex]])
                {
                    if (selectedTriangleIndices.Add(neighbor))
                        pending.Enqueue(neighbor);
                }
            }
        }
    }

    private void FloodFillIsland(Mesh mesh, int startingTriangleIndex, bool appendToSelection)
    {
        if (floodConnectivity == FloodConnectivity.SharedVertexIndices)
        {
            FloodFillConnectedVertices(mesh, startingTriangleIndex, appendToSelection);
            return;
        }
        if (floodConnectivity == FloodConnectivity.SelectLinked)
        {
            FloodFillLinked(mesh, startingTriangleIndex, appendToSelection);
            return;
        }

        int[] triangles = mesh.triangles;
        Vector3[] vertices = mesh.vertices;

        float cellSize = Mathf.Max(connectionTolerance, 0.00001f);
        float sqrTolerance = cellSize * cellSize;

        if (!appendToSelection)
        {
            selectedTriangleIndices.Clear();
            selectedVertexIndices.Clear();
        }

        if (selectedTriangleIndices.Contains(startingTriangleIndex))
            return;

        Dictionary<SpatialKey, List<int>> spatialVertexMap = new Dictionary<SpatialKey, List<int>>();
        Dictionary<SpatialKey, List<int>> spatialTriangleMap = new Dictionary<SpatialKey, List<int>>();

        for (int i = 0; i < vertices.Length; i++)
        {
            SpatialKey key = new SpatialKey(vertices[i], cellSize);
            if (!spatialVertexMap.TryGetValue(key, out List<int> list))
            {
                list = new List<int>();
                spatialVertexMap[key] = list;
            }
            list.Add(i);
        }

        for (int i = 0; i < triangles.Length; i += 3)
        {
            int triangleIndex = i / 3;
            HashSet<SpatialKey> keys = new HashSet<SpatialKey>
            {
                new SpatialKey(vertices[triangles[i]], cellSize),
                new SpatialKey(vertices[triangles[i + 1]], cellSize),
                new SpatialKey(vertices[triangles[i + 2]], cellSize)
            };

            foreach (SpatialKey key in keys)
            {
                if (!spatialTriangleMap.TryGetValue(key, out List<int> list))
                {
                    list = new List<int>();
                    spatialTriangleMap[key] = list;
                }
                list.Add(triangleIndex);
            }
        }

        Queue<int> queue = new Queue<int>();
        queue.Enqueue(startingTriangleIndex);
        selectedTriangleIndices.Add(startingTriangleIndex);

        while (queue.Count > 0)
        {
            int currentTriangle = queue.Dequeue();
            int baseTriIdx = currentTriangle * 3;

            if (baseTriIdx + 2 >= triangles.Length)
                continue;

            for (int i = 0; i < 3; i++)
            {
                int currentVertexIndex = triangles[baseTriIdx + i];
                Vector3 currentPosition = vertices[currentVertexIndex];
                SpatialKey currentKey = new SpatialKey(currentPosition, cellSize);

                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dz = -1; dz <= 1; dz++)
                        {
                            SpatialKey neighborKey = new SpatialKey
                            {
                                x = currentKey.x + dx,
                                y = currentKey.y + dy,
                                z = currentKey.z + dz
                            };

                            if (spatialVertexMap.TryGetValue(neighborKey, out List<int> closeVertices))
                            {
                                foreach (int vertexIndex in closeVertices)
                                {
                                    if (Vector3.SqrMagnitude(vertices[vertexIndex] - currentPosition) <= sqrTolerance)
                                        selectedVertexIndices.Add(vertexIndex);
                                }
                            }

                            if (!spatialTriangleMap.TryGetValue(neighborKey, out List<int> closeTriangles))
                                continue;

                            foreach (int neighborTriangle in closeTriangles)
                            {
                                if (selectedTriangleIndices.Contains(neighborTriangle))
                                    continue;

                                int neighborBase = neighborTriangle * 3;
                                if (neighborBase + 2 >= triangles.Length)
                                    continue;

                                bool connected = false;
                                for (int k = 0; k < 3; k++)
                                {
                                    Vector3 checkPosition = vertices[triangles[neighborBase + k]];
                                    if (Vector3.SqrMagnitude(checkPosition - currentPosition) <= sqrTolerance)
                                    {
                                        connected = true;
                                        break;
                                    }
                                }

                                if (!connected)
                                    continue;

                                selectedTriangleIndices.Add(neighborTriangle);
                                queue.Enqueue(neighborTriangle);
                            }
                        }
            }
        }
    }

    private void SelectAllTrianglesSharingClickedMaterial(Mesh mesh, int clickedTriangleIndex, bool appendToSelection)
    {
        if (mesh == null)
            return;

        int clickedSubmesh = GetSubmeshForGlobalTriangleIndex(mesh, clickedTriangleIndex);
        if (clickedSubmesh < 0)
            return;

        Material[] sourceMaterials = GetSourceMaterials();
        Material clickedMaterial = GetMaterialForSubmesh(sourceMaterials, clickedSubmesh);

        if (!appendToSelection)
        {
            selectedTriangleIndices.Clear();
            selectedVertexIndices.Clear();
        }

        AddAllTrianglesWithMatchingMaterial(mesh, clickedMaterial);
    }

    private void SelectAllTrianglesSharingCurrentSelectionMaterials(Mesh mesh, bool replaceSelection)
    {
        if (mesh == null || selectedTriangleIndices.Count == 0)
            return;

        Material[] sourceMaterials = GetSourceMaterials();
        List<Material> selectedMaterials = new List<Material>();

        foreach (int triIndex in selectedTriangleIndices)
        {
            int submesh = GetSubmeshForGlobalTriangleIndex(mesh, triIndex);
            if (submesh < 0)
                continue;

            Material material = GetMaterialForSubmesh(sourceMaterials, submesh);
            if (!ContainsMaterial(selectedMaterials, material))
                selectedMaterials.Add(material);
        }

        if (replaceSelection)
        {
            selectedTriangleIndices.Clear();
            selectedVertexIndices.Clear();
        }

        foreach (Material material in selectedMaterials)
            AddAllTrianglesWithMatchingMaterial(mesh, material);
    }

    private void AddAllTrianglesWithMatchingMaterial(Mesh mesh, Material targetMaterial)
    {
        Material[] sourceMaterials = GetSourceMaterials();
        int globalTriangleIndex = 0;

        for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
        {
            Material submeshMaterial = GetMaterialForSubmesh(sourceMaterials, submesh);
            int[] submeshTriangles = mesh.GetTriangles(submesh);
            bool materialMatches = MaterialsMatch(submeshMaterial, targetMaterial);

            for (int i = 0; i < submeshTriangles.Length; i += 3)
            {
                if (materialMatches)
                    AddTriangleToSelection(mesh, globalTriangleIndex);

                globalTriangleIndex++;
            }
        }
    }

    private void AddTriangleToSelection(Mesh mesh, int globalTriangleIndex)
    {
        int[] triangles = mesh.triangles;
        int baseIndex = globalTriangleIndex * 3;

        if (baseIndex + 2 >= triangles.Length)
            return;

        selectedTriangleIndices.Add(globalTriangleIndex);
        selectedVertexIndices.Add(triangles[baseIndex]);
        selectedVertexIndices.Add(triangles[baseIndex + 1]);
        selectedVertexIndices.Add(triangles[baseIndex + 2]);
    }

    private int GetSubmeshForGlobalTriangleIndex(Mesh mesh, int globalTriangleIndex)
    {
        if (mesh == null || globalTriangleIndex < 0)
            return -1;

        int runningTriangleIndex = 0;

        for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
        {
            int triangleCount = mesh.GetTriangles(submesh).Length / 3;

            if (globalTriangleIndex >= runningTriangleIndex && globalTriangleIndex < runningTriangleIndex + triangleCount)
                return submesh;

            runningTriangleIndex += triangleCount;
        }

        return -1;
    }

    private bool ContainsMaterial(List<Material> materials, Material material)
    {
        foreach (Material existing in materials)
        {
            if (MaterialsMatch(existing, material))
                return true;
        }

        return false;
    }

    private bool MaterialsMatch(Material a, Material b)
    {
        if (a == null && b == null)
            return true;

        if (a == null || b == null)
            return false;

        return a == b;
    }

    private void ExtractAndSaveIsland()
    {
        Mesh sourceMesh = GetTargetMesh();
        Transform sourceTransform = GetTargetTransform();

        if (selectedTriangleIndices.Count == 0 || sourceMesh == null || sourceTransform == null)
            return;

        string savePath = EditorUtility.SaveFilePanelInProject(
            "Save Mesh Island",
            "ExtractedIsland",
            "fbx",
            "Specify FBX asset target location"
        );

        if (string.IsNullOrEmpty(savePath))
            return;

        bool isSkinnedExport = targetSkinnedMeshRenderer != null && preserveSkinning;
        bool shouldSetOriginToGeometry = setOriginToGeometry && !isSkinnedExport;

        Vector3 geometryCenter = CalculateSelectedGeometryCenter(sourceMesh);

        Mesh isolatedMesh = new Mesh
        {
            name = Path.GetFileNameWithoutExtension(savePath),
            indexFormat = sourceMesh.indexFormat
        };

        ExtractedMeshData data = BuildExtractedMeshData(sourceMesh, geometryCenter, shouldSetOriginToGeometry, isSkinnedExport);

        if (data.Vertices.Count == 0)
        {
            EditorUtility.DisplayDialog("Mesh Island Export", "No vertices were extracted from the current selection.", "OK");
            return;
        }

        isolatedMesh.SetVertices(data.Vertices);

        if (data.UVs.Count == data.Vertices.Count)
            isolatedMesh.SetUVs(0, data.UVs);

        if (data.Normals.Count == data.Vertices.Count)
            isolatedMesh.SetNormals(data.Normals);

        if (data.Tangents.Count == data.Vertices.Count)
            isolatedMesh.SetTangents(data.Tangents);

        if (data.Colors.Count == data.Vertices.Count)
            isolatedMesh.SetColors(data.Colors);

        if (isSkinnedExport && data.BoneWeights.Count == data.Vertices.Count)
        {
            isolatedMesh.boneWeights = data.BoneWeights.ToArray();
            isolatedMesh.bindposes = sourceMesh.bindposes;
        }

        isolatedMesh.subMeshCount = data.SubmeshTriangles.Count;
        for (int i = 0; i < data.SubmeshTriangles.Count; i++)
            isolatedMesh.SetTriangles(data.SubmeshTriangles[i], i);

        isolatedMesh.RecalculateBounds();

        if (data.Normals.Count != data.Vertices.Count)
            isolatedMesh.RecalculateNormals();

        if (data.Tangents.Count != data.Vertices.Count)
            isolatedMesh.RecalculateTangents();

        string directory = Path.GetDirectoryName(savePath);
        string fileName = Path.GetFileNameWithoutExtension(savePath);
        string meshPath = AssetDatabase.GenerateUniqueAssetPath(Path.Combine(directory, fileName + "_ExtractedMesh.asset").Replace("\\", "/"));
        string prefabPath = AssetDatabase.GenerateUniqueAssetPath(Path.Combine(directory, fileName + ".prefab").Replace("\\", "/"));

        AssetDatabase.CreateAsset(isolatedMesh, meshPath);
        AssetDatabase.SaveAssets();

        GameObject tempGO = CreateTemporaryExportObject(fileName, isolatedMesh, data.Materials.ToArray(), isSkinnedExport);

        if (shouldSetOriginToGeometry)
        {
            tempGO.transform.position = sourceTransform.TransformPoint(geometryCenter);
            tempGO.transform.rotation = sourceTransform.rotation;
            tempGO.transform.localScale = sourceTransform.lossyScale;
        }
        else
        {
            tempGO.transform.position = sourceTransform.position;
            tempGO.transform.rotation = sourceTransform.rotation;
            tempGO.transform.localScale = sourceTransform.lossyScale;
        }

#if UNITY_EDITOR
        ModelExporter.ExportObject(savePath, tempGO);
#endif
        AssetDatabase.Refresh();

        GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(savePath);
        if (fbxAsset != null)
        {
            GameObject prefabInstance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            Renderer prefabRenderer = prefabInstance.GetComponentInChildren<Renderer>(true);
            if (prefabRenderer != null)
                prefabRenderer.sharedMaterials = data.Materials.ToArray();

            PrefabUtility.SaveAsPrefabAsset(prefabInstance, prefabPath);
            DestroyImmediate(prefabInstance);
        }

        DestroyImmediate(tempGO);

        ClearSelection();
        SceneView.RepaintAll();
        AssetDatabase.Refresh();

        Debug.Log($"[Mesh Island Tool] Exported selected island to {savePath}. Mesh asset: {meshPath}. Prefab: {prefabPath}");
    }

    private GameObject CreateTemporaryExportObject(string name, Mesh isolatedMesh, Material[] materials, bool isSkinnedExport)
    {
        GameObject tempGO = new GameObject(name);

        if (isSkinnedExport)
        {
            SkinnedMeshRenderer smr = tempGO.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = isolatedMesh;
            smr.sharedMaterials = materials;
            smr.bones = targetSkinnedMeshRenderer.bones;
            smr.rootBone = targetSkinnedMeshRenderer.rootBone;
            smr.updateWhenOffscreen = targetSkinnedMeshRenderer.updateWhenOffscreen;
            smr.skinnedMotionVectors = targetSkinnedMeshRenderer.skinnedMotionVectors;
            smr.quality = targetSkinnedMeshRenderer.quality;
        }
        else
        {
            MeshFilter mf = tempGO.AddComponent<MeshFilter>();
            MeshRenderer mr = tempGO.AddComponent<MeshRenderer>();
            mf.sharedMesh = isolatedMesh;
            mr.sharedMaterials = materials;
        }

        return tempGO;
    }

    private class ExtractedMeshData
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<Vector2> UVs = new List<Vector2>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Vector4> Tangents = new List<Vector4>();
        public readonly List<Color> Colors = new List<Color>();
        public readonly List<BoneWeight> BoneWeights = new List<BoneWeight>();
        public readonly List<List<int>> SubmeshTriangles = new List<List<int>>();
        public readonly List<Material> Materials = new List<Material>();
        public readonly Dictionary<int, int> OldToNewVertexMap = new Dictionary<int, int>();
    }

    private ExtractedMeshData BuildExtractedMeshData(Mesh sourceMesh, Vector3 geometryCenter, bool shouldSetOriginToGeometry, bool copySkinning)
    {
        ExtractedMeshData data = new ExtractedMeshData();
        Material[] sourceMaterials = GetSourceMaterials();

        bool hasUVs = sourceMesh.uv != null && sourceMesh.uv.Length == sourceMesh.vertexCount;
        bool hasNormals = sourceMesh.normals != null && sourceMesh.normals.Length == sourceMesh.vertexCount;
        bool hasTangents = sourceMesh.tangents != null && sourceMesh.tangents.Length == sourceMesh.vertexCount;
        bool hasColors = sourceMesh.colors != null && sourceMesh.colors.Length == sourceMesh.vertexCount;
        bool hasBoneWeights = copySkinning && sourceMesh.boneWeights != null && sourceMesh.boneWeights.Length == sourceMesh.vertexCount;

        if (deleteUnusedMaterialSlots)
        {
            Dictionary<int, int> oldSubmeshToNewSubmesh = new Dictionary<int, int>();
            int globalTriangleIndex = 0;

            for (int oldSubmesh = 0; oldSubmesh < sourceMesh.subMeshCount; oldSubmesh++)
            {
                int[] oldSubmeshTriangles = sourceMesh.GetTriangles(oldSubmesh);

                for (int i = 0; i < oldSubmeshTriangles.Length; i += 3)
                {
                    if (!selectedTriangleIndices.Contains(globalTriangleIndex))
                    {
                        globalTriangleIndex++;
                        continue;
                    }

                    if (!oldSubmeshToNewSubmesh.TryGetValue(oldSubmesh, out int newSubmesh))
                    {
                        newSubmesh = data.SubmeshTriangles.Count;
                        oldSubmeshToNewSubmesh[oldSubmesh] = newSubmesh;
                        data.SubmeshTriangles.Add(new List<int>());
                        data.Materials.Add(GetMaterialForSubmesh(sourceMaterials, oldSubmesh));
                    }

                    AddTriangleToData(
                        sourceMesh,
                        oldSubmeshTriangles[i],
                        oldSubmeshTriangles[i + 1],
                        oldSubmeshTriangles[i + 2],
                        geometryCenter,
                        shouldSetOriginToGeometry,
                        hasUVs,
                        hasNormals,
                        hasTangents,
                        hasColors,
                        hasBoneWeights,
                        data,
                        data.SubmeshTriangles[newSubmesh]
                    );

                    globalTriangleIndex++;
                }
            }
        }
        else
        {
            for (int i = 0; i < sourceMesh.subMeshCount; i++)
            {
                data.SubmeshTriangles.Add(new List<int>());
                data.Materials.Add(GetMaterialForSubmesh(sourceMaterials, i));
            }

            int globalTriangleIndex = 0;

            for (int submesh = 0; submesh < sourceMesh.subMeshCount; submesh++)
            {
                int[] oldSubmeshTriangles = sourceMesh.GetTriangles(submesh);

                for (int i = 0; i < oldSubmeshTriangles.Length; i += 3)
                {
                    if (selectedTriangleIndices.Contains(globalTriangleIndex))
                    {
                        AddTriangleToData(
                            sourceMesh,
                            oldSubmeshTriangles[i],
                            oldSubmeshTriangles[i + 1],
                            oldSubmeshTriangles[i + 2],
                            geometryCenter,
                            shouldSetOriginToGeometry,
                            hasUVs,
                            hasNormals,
                            hasTangents,
                            hasColors,
                            hasBoneWeights,
                            data,
                            data.SubmeshTriangles[submesh]
                        );
                    }

                    globalTriangleIndex++;
                }
            }
        }

        return data;
    }

    private void AddTriangleToData(
        Mesh sourceMesh,
        int oldA,
        int oldB,
        int oldC,
        Vector3 geometryCenter,
        bool shouldSetOriginToGeometry,
        bool hasUVs,
        bool hasNormals,
        bool hasTangents,
        bool hasColors,
        bool hasBoneWeights,
        ExtractedMeshData data,
        List<int> targetTriangleList
    )
    {
        targetTriangleList.Add(GetOrCreateVertex(sourceMesh, oldA, geometryCenter, shouldSetOriginToGeometry, hasUVs, hasNormals, hasTangents, hasColors, hasBoneWeights, data));
        targetTriangleList.Add(GetOrCreateVertex(sourceMesh, oldB, geometryCenter, shouldSetOriginToGeometry, hasUVs, hasNormals, hasTangents, hasColors, hasBoneWeights, data));
        targetTriangleList.Add(GetOrCreateVertex(sourceMesh, oldC, geometryCenter, shouldSetOriginToGeometry, hasUVs, hasNormals, hasTangents, hasColors, hasBoneWeights, data));
    }

    private int GetOrCreateVertex(
        Mesh sourceMesh,
        int oldVertexIndex,
        Vector3 geometryCenter,
        bool shouldSetOriginToGeometry,
        bool hasUVs,
        bool hasNormals,
        bool hasTangents,
        bool hasColors,
        bool hasBoneWeights,
        ExtractedMeshData data
    )
    {
        if (data.OldToNewVertexMap.TryGetValue(oldVertexIndex, out int newVertexIndex))
            return newVertexIndex;

        newVertexIndex = data.Vertices.Count;
        data.OldToNewVertexMap[oldVertexIndex] = newVertexIndex;

        Vector3 vertex = sourceMesh.vertices[oldVertexIndex];
        if (shouldSetOriginToGeometry)
            vertex -= geometryCenter;

        data.Vertices.Add(vertex);

        if (hasUVs)
            data.UVs.Add(sourceMesh.uv[oldVertexIndex]);

        if (hasNormals)
            data.Normals.Add(sourceMesh.normals[oldVertexIndex]);

        if (hasTangents)
            data.Tangents.Add(sourceMesh.tangents[oldVertexIndex]);

        if (hasColors)
            data.Colors.Add(sourceMesh.colors[oldVertexIndex]);

        if (hasBoneWeights)
            data.BoneWeights.Add(sourceMesh.boneWeights[oldVertexIndex]);

        return newVertexIndex;
    }

    private Vector3 CalculateSelectedGeometryCenter(Mesh sourceMesh)
    {
        int[] triangles = sourceMesh.triangles;
        Vector3 center = Vector3.zero;
        int count = 0;

        foreach (int triIndex in selectedTriangleIndices)
        {
            int baseIdx = triIndex * 3;
            if (baseIdx + 2 >= triangles.Length)
                continue;

            center += sourceMesh.vertices[triangles[baseIdx]];
            center += sourceMesh.vertices[triangles[baseIdx + 1]];
            center += sourceMesh.vertices[triangles[baseIdx + 2]];
            count += 3;
        }

        return count > 0 ? center / count : Vector3.zero;
    }

    private Material GetMaterialForSubmesh(Material[] materials, int submesh)
    {
        if (materials == null || submesh < 0 || submesh >= materials.Length)
            return null;

        return materials[submesh];
    }

    private void ClearSelection()
    {
        selectedTriangleIndices.Clear();
        selectedVertexIndices.Clear();
    }
}