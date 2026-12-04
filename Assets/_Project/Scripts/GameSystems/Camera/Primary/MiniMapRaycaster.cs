// using UnityEngine;
// using UnityEngine.EventSystems;
// using BitCraft.Spacetime;
//
// namespace BitCraft
// {
//     public class MiniMapRaycaster : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
//     {
//         private RectTransform RectTransform => transform as RectTransform;
//         private bool Hover { get; set; }
//         private bool Pressed { get; set; }
//
//         private Vector2 LastTexCoords { get; set; }
//
//         private Camera MiniMapCamera { get; set; }
//
//         private void Start()
//         {
//             MiniMapCamera = MinimapRotation.Instance.GetComponent<Camera>();
//         }
//
//         public void OnPointerDown(PointerEventData eventData)
//         {
//             Pressed = true;
//
//             if (!Hover || !GetTexCoords(eventData.position, out var texCoords) || Player.Local == null || Player.Local.State.Incapacitated)
//             {
//                 return;
//             }
//
//             LastTexCoords = texCoords;
//             MoveTo(LastTexCoords);
//         }
//
//         public void OnPointerUp(PointerEventData eventData) => Pressed = false;
//
//         public void OnPointerEnter(PointerEventData eventData) => Hover = true;
//
//         public void OnPointerExit(PointerEventData eventData) => Hover = false;
//
//         private bool GetTexCoords(Vector2 screenPosition, out Vector2 texCoords)
//         {
//             if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(RectTransform, screenPosition, null, out var localCursor))
//             {
//                 texCoords = Vector2.negativeInfinity;
//                 return false;
//             }
//
//             var rect = RectTransform.rect;
//             texCoords = (localCursor + rect.size * 0.5f) / rect.size;
//
//             if (texCoords.x < 0 || texCoords.x > 1 || texCoords.y < 0 || texCoords.y > 1)
//             {
//                 return false;
//             }
//
//             return true;
//         }
//
//         private void MoveTo(Vector2 texCoords)
//         {
//             var worldPoint = MiniMapCamera.ViewportToWorldPoint(texCoords);
//             var hexCoords = FloatHexTile.FromPosition(worldPoint, Dimensions.CurrentDimensionId);
//
//             if (Player.Local.Deployable != null)
//             {
//                 var deployableDesc = DeployableDescV4.Get(Player.Local.Deployable.State.DeployableDescriptionId);
//                 LocalPlayerAction.FollowDeployablePathTo(hexCoords, deployableDesc.MovementType);
//             }
//             else
//             {
//                 LocalPlayerAction.FollowPathTo(hexCoords);
//             }
//         }
//     }
// }