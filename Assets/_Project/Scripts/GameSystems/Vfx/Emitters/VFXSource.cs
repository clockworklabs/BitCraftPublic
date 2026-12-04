using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.VFX
{
    public class VFXSource : MonoBehaviour
    {
        [SerializeReference, EmbeddedProperty]
        public VFXSourceBehaviour behaviour;

        public ulong EntityId => Entity?.EntityId ?? 0;

        public IEntity Entity
        {
            get
            {
                _entity ??= GetComponentInParent<IEntity>();
                if (_entity == null)
                    Debug.LogError($"VFXEmitter {name} cannot find its IEntity component.", this);
                return _entity;
            }
        }
        private IEntity _entity;
        private bool _initialized;

        private void Start()
        {
            if (behaviour == null)
            {
                Debug.LogError("Behavior can't be null. Disabling VfxSource", this);
                enabled = false;
                return;
            }

            // This behaviour has to happen in start to give the entityId time to be populated.
            behaviour.Initialize(this);
            _initialized = true;
            OnEnable();
        }

        private void OnEnable()
        {
            if (_initialized)
            {
                behaviour.OnEnable();
                VfxUpdateManager.Instance?.RegisterFixedUpdateListener(behaviour);
                VfxUpdateManager.Instance?.RegisterUpdateListener(behaviour);
            }
        }

        private void OnDisable()
        {
            if (behaviour != null)
            {
                behaviour.OnDisable();
            }

            VfxUpdateManager.Instance?.UnregisterFixedUpdateListener(behaviour);
            VfxUpdateManager.Instance?.UnregisterUpdateListener(behaviour);
        }

        private void OnDrawGizmosSelected()
        {
            if (behaviour != null)
            {
                behaviour.OnDrawGizmosSelected();
            }
        }
    }
}