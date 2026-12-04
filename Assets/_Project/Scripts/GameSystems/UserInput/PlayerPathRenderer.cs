// using UnityEngine;
// using System.Collections.Generic;
// using BitCraft.Spacetime;
//
// public class PlayerPathRenderer : MonoBehaviour
// {
//     LineRenderer _lineRenderer;
//
//     [SerializeField]
//     private float _defaultWidth = 20f;
//
//     private static PlayerPathRenderer Shared { get; set; }
//
//
//     private void Awake()
//     {
//         _lineRenderer = GetComponent<LineRenderer>();
//         Shared = this;
//     }
//
//     private void OnDestroy()
//     {
//         Shared = null;
//     }
//
//     public static void SetPath(List<WorldPathFinder.PathfindingResult.PathNode> path, int index, bool enable)
//     {
//         if (!enable || index >= path.Count || Player.Local == null)
//         {
//             Shared._lineRenderer.enabled = false;
//             return;
//         }
//
//         Shared.DrawPath(path, index);
//     }
//
//     private void DrawPath(List<WorldPathFinder.PathfindingResult.PathNode> path, int index)
//     {
//         var iconManager = MainSceneController.Shared.CameraController.IconManager;
//         float width = _defaultWidth * (iconManager.IsShowingMap ? iconManager.MapScale : iconManager.MiniMapIconsScale);
//
//         if (width > 0f) // width turns to 0 during the start of the transition. We want to keep the line constant during that time.
//         {
//             _lineRenderer.startWidth = width;
//             _lineRenderer.endWidth = width;
//         }
//
//         int pathCount = path.Count - index;
//
//         _lineRenderer.positionCount = pathCount + 1;
//
//         _lineRenderer.SetPosition(0, Player.Local.transform.position);
//
//         int j = 1;
//         for (int i = index; i < path.Count; i++)
//         {
//             var pos = path[i].Position.ToCenterPosition();
//             _lineRenderer.SetPosition(j++, pos);
//         }
//
//         _lineRenderer.enabled = true;
//
//     }
// }