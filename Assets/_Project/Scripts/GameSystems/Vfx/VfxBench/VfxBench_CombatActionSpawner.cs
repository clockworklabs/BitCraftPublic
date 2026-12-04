using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BitCraft.VFX
{
    public class VFXBench_CombatActionSpawner : MonoBehaviour
    {
        [Serializable]
        private class Group
        {
            public bool npc;
            public string groupName;
            public float loopTime = 3;

            [HideIf(nameof(npc))]
            public WeaponType weaponType;

            [HideIf(nameof(npc))]
            public Mesh weaponMesh;

            [ShowIf(nameof(npc))]
            public GameObject npcPrefab;

            [ShowIf(nameof(npc))]
            public Enemy enemy;

            public List<CombatAction> Actions { get; set; }
        }

        [SerializeField, ListDrawerSettings(ListElementLabelName = "groupName")]
        private List<Group> groups;

        public Transform spawnsParent;
        public GameObject displayGroupPrefab;
        public GameObject animatedPlayerCharPrefab;
        public GameObject targetPrefab;
        public float verticalSpacing;
        public float horizontalSpacing;
        public float displaySize;

#if UNITY_EDITOR
        [Button]
        public void Spawn()
        {
            for (int i = spawnsParent.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(spawnsParent.GetChild(i).gameObject);
            }

            PopulateGroups();

            float z = 0;
            foreach (var group in groups)
            {
                Spawn(group, z);
                z -= verticalSpacing;
            }
        }

        private void PopulateGroups()
        {
            foreach (var group in groups)
            {
                if (group.npc)
                {
                    group.Actions = group.enemy.combatActions;
                }
                else
                {
                    group.Actions = StaticDataCache<CombatAction>.Get()
                    .Where(a => a.requiredWeapons.FirstOrDefault() == group.weaponType)
                    .ToList();
                }
            }
        }

        private void Spawn(Group group, float z)
        {
            var groupObj = (GameObject)PrefabUtility.InstantiatePrefab(displayGroupPrefab, transform);
            groupObj.transform.parent = spawnsParent;
            var groupComponent = groupObj.GetComponent<VFXBench_DisplayGroup>();
            groupObj.transform.localPosition = new Vector3(0, 0, z);

            groupComponent.Setup(displaySize, horizontalSpacing, group.groupName);
            groupObj.name = group.groupName;

            var slot = 0;
            foreach (var action in group.Actions)
            {
                // Spawn Entity
                var prefab = group.npc ? group.npcPrefab : animatedPlayerCharPrefab;
                var animName = group.npc
                    ? action.attackAnimation.npcAnimationName
                    : action.attackAnimation.playerAnimationStateName;
                var display = groupComponent.AddDisplay(prefab, slot, action.DisplayName, $"Animation: {animName}");
                var spawnedPrefab = display.SpawnedPrefab;
                spawnedPrefab.transform.forward = Vector3.right;
                
                // Add buff attachment component
                var attachmentComponent = spawnedPrefab.AddComponent<VFXBench_BuffAttachmentPoints>();
                if (group.npc)
                {
                    var enemyComponent = spawnedPrefab.GetComponentInChildren<EnemyEntity>();
                    attachmentComponent.CopyEnemy(enemyComponent);
                }
                else
                {
                    var transforms = spawnedPrefab.GetComponentInChildren<CharacterTransforms>();
                    attachmentComponent.CopyPlayer(transforms);
                }
                
                // Add animation component
                var animComponent = display.gameObject.AddComponent<VfxBench_AnimLayerBlendTest>();
                var animator = animComponent.GetComponentInChildren<Animator>();
                animComponent.animator = animator;
                animComponent.combatAction = action;
                animComponent.loopTime = group.loopTime;
                
                // Spawn Target
                var target = (GameObject)PrefabUtility.InstantiatePrefab(targetPrefab);
                target.transform.parent = animComponent.transform;
                var dist = action.projectileSpeed <= 0 ? 12 : 17;
                target.transform.position = animator.transform.position + animator.transform.forward * dist;
                animComponent.target = target;
                
                if (group.npc)
                {
                    animComponent.forcedMode = true;
                    animComponent.forcePlayStateName = action.attackAnimation.npcAnimationName;
                    CleanUpEnemy(spawnedPrefab, out var rangedAttackOrigin);
                    animComponent.rangedAttackOriginOverride = rangedAttackOrigin;
                }
                else
                {
                    var toolTransform = spawnedPrefab.transform.DeepFind("Tool_R");
                    toolTransform.GetComponent<SkinnedMeshRenderer>().sharedMesh = group.weaponMesh;
					var traversalAnim = spawnedPrefab.GetComponentInChildren<PlayerTraversalAnimator>();
                	traversalAnim.enabled = false;
                }

                slot++;
            }
        }

        private void CleanUpEnemy(GameObject spawnedPrefab, out Transform rangedAttackOrigin)
        {
            var entity = spawnedPrefab.GetComponentInChildren<EnemyEntity>();
            rangedAttackOrigin = null;
            if (entity != null)
            {
                rangedAttackOrigin = entity.RangedAttackOrigin;
                DestroyImmediate(entity);
            }

            var speedo = spawnedPrefab.GetComponentInChildren<EnemyAnimationSpeedometer>();
            if (speedo != null)
            {
                DestroyImmediate(speedo);
            }
            
            var meb = spawnedPrefab.GetComponentInChildren<MobileEntityBehavior>();
            if (meb != null)
            {
                DestroyImmediate(meb);
            }
        }
#endif
    }
}