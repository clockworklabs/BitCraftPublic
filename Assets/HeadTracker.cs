using UnityEngine;

namespace BitCraft
{
    public class HeadTracker : MonoBehaviour
    {
        public Transform headTargetObject;
        public Transform sourceLocation;
        public float speed = 1f;

        private Transform targetTransform;

        public void SetTarget(ulong targetEntityId)
        {
            targetTransform = null;

            if (targetEntityId != 0)
            {
                var vem = MainSceneController.Shared.VisibleEntityManager;
                if (vem.Players.TryGetValue(targetEntityId, out var player))
                {
                    targetTransform = player.transform;
                }
                else if (vem.Buildings.TryGetValue(targetEntityId, out var building))
                {
                    targetTransform = building.Model.transform;
                }
                else if (vem.Enemies.TryGetValue(targetEntityId, out var enemy))
                {
                    targetTransform = enemy.transform;
                }
            }
        }


        void Update()
        {
            // Smoothly Track
            if (targetTransform != null)
            {
                var angle = Vector3.Angle(transform.forward, targetTransform.position - transform.position);
                if (angle > 90) //Don't look at player when running away
                {
                    headTargetObject.position = Vector3.Lerp(headTargetObject.position, transform.position + transform.forward * 10, speed);
                }
                else
                {
                    headTargetObject.position = Vector3.Lerp(headTargetObject.position, targetTransform.position, speed);
                }
            }
            else
            {
                headTargetObject.position = Vector3.Lerp(headTargetObject.position, sourceLocation.position, speed);
            }
        }
    }
}
