using System.Collections;
using BitCraft.VFX;
using UnityEngine;

namespace BitCraft
{
    public class ElevatorBasket : MonoBehaviour
    {
        [SerializeField] private GameObject _topRope;
        [SerializeField] private GameObject _bottomRope;
        [SerializeField] private float _ropeScalingFactor;
        [SerializeField] private Transform _playerParent;
        [SerializeField] private VfxReference _basketPoof;
        [SerializeField] private VfxReference _playerPoof;

        private Vector3 _floatingOriginOffsetDeltaSinceStart;

        private void OnEnable()
        {
            FloatingOriginManager.OriginShifted += FloatingOriginManager_OnOriginShifted;
        }

        private void OnDisable()
        {
            FloatingOriginManager.OriginShifted -= FloatingOriginManager_OnOriginShifted;
        }

        private void FloatingOriginManager_OnOriginShifted(Vector3 offsetDelta)
        {
            transform.position += offsetDelta;
            _floatingOriginOffsetDeltaSinceStart += offsetDelta;
        }

        public void StartTraversal(Player player, ElevatorPlatform originPlatform, ElevatorPlatform destinationPlatform, long endTime)
        {
            _floatingOriginOffsetDeltaSinceStart = Vector3.zero;
            ParentPlayer(player);
            StartCoroutine(Traverse(originPlatform, destinationPlatform, endTime));
        }

        public void StopTraversal(Player player, ElevatorPlatform destinationPlatform)
        {
            Vfx.PlayOneShot(_basketPoof, transform);
            Vfx.PlayOneShot(_playerPoof, transform.position, transform.rotation, player.Animator.transform.localScale, gameObject);
            Vfx.PlayOneShot(_playerPoof, player.Animator.transform);

            player.transform.SetParent(null);
            player.transform.forward = -destinationPlatform.transform.forward;

            player.UpdateSwim();
            player.Animator.ResetGroundedState();
            player.Animator.TraversalAnimator.SetTargetSpeed(0f, 0f);
            player.Animator.TraversalAnimator.enabled = true;
        }

        private void ParentPlayer(Player player)
        {
            Vfx.PlayOneShot(_basketPoof, transform);
            Vfx.PlayOneShot(_playerPoof, transform.position, transform.rotation, player.Animator.transform.localScale, gameObject);
            Vfx.PlayOneShot(_playerPoof, player.Animator.transform);

            if (Player.IsLocal(player.EntityId))
            {
                player.StopMove(false);
            }
            else
            {
                player.CancelAllAnimations();
            }

            player.transform.SetParent(_playerParent);
            player.transform.localPosition = Vector3.zero;
            player.transform.localRotation = Quaternion.identity;

            player.UpdateSwim();
            player.Animator.ResetGroundedState();
            player.Animator.TraversalAnimator.SetTargetSpeed(0f, 0f);
            player.Animator.TraversalAnimator.enabled = false;
        }

        private Vector3 GetBasketStartPosition(ElevatorPlatform elevatorPlatform, bool isAscending)
        {
            var basketRopePosition = isAscending ? _bottomRope.transform.position : _topRope.transform.position;
            var basketRopeOffset = basketRopePosition - transform.position;

            return elevatorPlatform.RopePosition - basketRopeOffset;
        }

        private IEnumerator Traverse(ElevatorPlatform originPlatform, ElevatorPlatform destinationPlatform, long endTime)
        {
            var isAscending = originPlatform.transform.position.y < destinationPlatform.transform.position.y;
            var origin = GetBasketStartPosition(originPlatform, isAscending);
            var destination = GetBasketStartPosition(destinationPlatform, !isAscending);
            var elapsed = 0f;
            var startTime = ServerTime.CurrentTime;
            var duration = endTime - startTime;
            var topRopeAnchor = isAscending ? destinationPlatform.RopePosition : originPlatform.RopePosition;
            var bottomRopeAnchor = isAscending ? originPlatform.RopePosition : destinationPlatform.RopePosition;

            transform.forward = isAscending ? originPlatform.transform.forward : destinationPlatform.transform.forward;

            while (elapsed < duration)
            {
                elapsed = ServerTime.CurrentTime - startTime;

                transform.position = Vector3.Lerp(origin + _floatingOriginOffsetDeltaSinceStart, destination + _floatingOriginOffsetDeltaSinceStart, elapsed / duration);
                ScaleRope(_topRope.transform, topRopeAnchor);
                ScaleRope(_bottomRope.transform, bottomRopeAnchor);

                yield return null;
            }
        }

        private void ScaleRope(Transform ropeTransform, Vector3 anchor)
        {
            var deltaY = Mathf.Abs((anchor - ropeTransform.position).y);
            ropeTransform.localScale = new Vector3(1, deltaY * _ropeScalingFactor, 1);
        }
    }
}