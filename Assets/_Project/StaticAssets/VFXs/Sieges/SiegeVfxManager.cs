// using System.Collections;
// using System.Collections.Generic;
// using System.Linq;
// using BitCraft.Spacetime;
// using BitCraft.StaticData;
// using UnityEngine;
//
// namespace BitCraft
// {
//     public class SiegeVfxManager : MonoBehaviour
//     {
//         private struct Attack
//         {
//             public ulong SiegeEngineId;
//             public float TimerOffset;
//         }
//         
//         [SerializeField]
//         private Deployable siegeEngineDesc;
//
//         private List<Attack> _attacks = new();
//         
//         void Start()
//         {
//
//             
//             SpacetimeService.conn.Db.DeployableState.OnUpdate +=  OnDeployableStateUpdate;
//         }
//
//         private void OnDeployableStateUpdate(DeployableState oldvalue, DeployableState newvalue, EventContext dbevent)
//         {
//             throw new System.NotImplementedException();
//         }
//
//         private void UpdateTimers()
//         {
//             var nearbyEngines = SpacetimeService.conn.Db.DeployableState.DeployableDescriptionId.Filter(siegeEngineDesc.id).
//                 Where(v => SpacetimeService.conn.Db.LocationState.EntityId.Find(v.EntityId) != null).ToList();
//             var attacksListUnchanged = _attacks.All(a => nearbyEngines.Any(v => v.EntityId == a.SiegeEngineId));
//             if (attacksListUnchanged)
//             {
//                 return;
//             }
//
//             _attacks = nearbyEngines.Select(v => new Attack
//             {
//                 SiegeEngineId = v.EntityId,
//                 TimerOffset = 0
//             }).ToList();
//         }
//     }
// }