using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft
{
    public class HeadTrackPlayer : MonoBehaviour
    {
        public Transform headTargetObject;
        public Transform sourceLocation;
        public float maxDistance = 30f;
        public float speed = 1f;

        void Update()
        {
            if (MainSceneController.Shared == null || MainSceneController.Shared.VisibleEntityManager == null)
            {
                return;
            }
            
            // Get all possible Targets
            var vemPlayers = MainSceneController.Shared.VisibleEntityManager.Players;
            var currentDistance = float.MaxValue;
            ulong currentTargetEntityId = 0;
            float maxDistance2 = maxDistance * maxDistance;
            foreach (var (entityId, player) in vemPlayers)
            {
                if (((UnityEngine.Object)player) != null)
                {
                    var targetDist = (player.transform.position - sourceLocation.position).sqrMagnitude;
                    if (targetDist <= maxDistance2 && targetDist <= currentDistance)
                    {
                        currentDistance = targetDist;
                        currentTargetEntityId = entityId;
                    }
                }
            }

            NPCHeadTrackPOI currentTarget = null;
            if (currentTargetEntityId != 0)
            {
                var player = MainSceneController.Shared.VisibleEntityManager.Players[currentTargetEntityId];
                if (player != null)
                {
                    currentTarget = player.GetComponentInChildren<NPCHeadTrackPOI>(true);
                }
            }
            // Smoothly Track
            if (currentTarget != null)
            {
                headTargetObject.position = Vector3.Lerp(headTargetObject.position, currentTarget.transform.position, speed);
            }
            else
            {
                headTargetObject.position = Vector3.Lerp(headTargetObject.position, sourceLocation.position, speed);
            }
        }
    }
}
