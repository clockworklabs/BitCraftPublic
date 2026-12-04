using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.VFX
{
    [Serializable]
    public abstract class VFXSourceBehaviour
    {
        protected VFXSource Source;
        protected IEntity Entity => Source.Entity;
        protected ulong EntityId => Source.EntityId;
        protected Transform Transform => Source.transform;
        protected GameObject GameObject => Source.gameObject;

        [PureLabel, PropertyOrder(-1)]
        private string Description => GetDescription();

        public virtual void Initialize(VFXSource source)
        {
            Source = source;
        }

        public abstract void OnEnable();
        public abstract void OnDisable();

        public abstract string GetDescription();

        public virtual bool ListenForFixedUpdates => false;
        public virtual void FixedUpdate() { }
        public virtual bool ListenForUpdates => false;
        public virtual void Update() { }
        public virtual void OnDrawGizmosSelected() { }
    }
}