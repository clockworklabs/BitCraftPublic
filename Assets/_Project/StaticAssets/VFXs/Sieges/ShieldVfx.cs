using System;
using System.Collections;
using System.Collections.Generic;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft
{
    public class ShieldVfx : MonoBehaviour
    {
        [SerializeField]
        private Animator animator;

        [SerializeField]
        private List<Transform> transformsToRotateTowardsImpact;

        [SerializeField]
        private MeshRenderer shieldRenderer;

        [SerializeField]
        private GameObject shieldMeshRoot;

        [field: SerializeField]
        public Transform ShootTarget { get; private set; }

        [field: SerializeField]
        public float ShieldRadius { get; private set; }

        [field: SerializeField]
        public float TimeToExplosion { get; private set; }

        public bool ShieldActive { get; private set; }
        private ulong EntityId => _entity?.EntityId ?? 0;

        private static int _triggerId = Animator.StringToHash("PlayShieldAnim");
        private static int _hitOriginId = Shader.PropertyToID("_HitOrigin");
        private IEntity _entity;
        private bool _initialized;

        [Button]
        public void DebugPlayShieldAnim()
        {
            animator.SetTrigger(_triggerId);
        }

        [Button]
        public void ToggleShield()
        {
            SetShieldActive(!ShieldActive);
        }

        public void PlayShieldAnim(Vector3 impactPoint)
        {
            shieldRenderer.material.SetVector(_hitOriginId, impactPoint);
            foreach (var t in transformsToRotateTowardsImpact)
            {
                var pos = t.position;
                pos = new Vector3(pos.x, impactPoint.y, pos.z);

                t.position = pos;
                t.forward = impactPoint - pos;
            }
            animator.SetTrigger(_triggerId);
        }

        private void Awake()
        {
            ForceSetShieldActive(ShieldActive);
        }

        private void OnEnable()
        {
            SpacetimeService.global.Db.EmpireNodeSiegeState.OnUpdate += OnSiegeStateUpdate;
            UpdateShieldState();
        }

        private void Update()
        {
            if (!_initialized)
            {
                // Kinda have to do this here, IEntity only gets added after it's spawned.
                _entity = GetComponentInParent<IEntity>();
                UpdateShieldState();
                _initialized = true;
            }
        }

        private void OnDisable()
        {
            SpacetimeService.global.Db.EmpireNodeSiegeState.OnUpdate -= OnSiegeStateUpdate;
            _initialized = false;
        }

        private void OnSiegeStateUpdate(Global.EventContext dbevent, Global.EmpireNodeSiegeState oldvalue, Global.EmpireNodeSiegeState newvalue)
        {
            UpdateShieldState();
        }

        private void UpdateShieldState()
        {
            if (SpacetimeService.conn == null)
            {
                return;
            }

            var isUnderSiege = Global.EmpireNodeSiegeState.TryGetActiveDefenderSiege(EntityId, out _);
            SetShieldActive(isUnderSiege);
        }

        private void SetShieldActive(bool active)
        {
            if (ShieldActive == active)
            {
                return;
            }
            ForceSetShieldActive(active);
        }

        private void ForceSetShieldActive(bool active)
        {
            ShieldActive = active;
            shieldMeshRoot.SetActive(active);
        }
    }
}