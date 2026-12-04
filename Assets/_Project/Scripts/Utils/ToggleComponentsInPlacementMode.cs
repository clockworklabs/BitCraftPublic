using System;
using System.Collections;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft
{
    [TypeInfoBox("Sets the active state of the listed components when this entity recieves and EntityID. " +
                 "Using this, you can have different objects enabled or disabled depending on whether this object is in " +
                 "placement mode or not.")]
    public class ToggleComponentsInPlacementMode : MonoBehaviour
    {
        [FormerlySerializedAs("componentsToDisable")]
        public List<Behaviour> componentsToToggle;
        [FormerlySerializedAs("particlesToDisable")]
        public List<ParticleSystem> particlesToToggle;
        public List<Renderer> renderersToToggle;

        [FormerlySerializedAs("stateDuringPlacementMode")]
        public bool enabledStateDuringPlacementMode;

        private IEntity _entity;

        private void Start()
        {
            _entity = GetComponentInParent<IEntity>();
            if (_entity == null)
            {
                Debug.LogError(
                    $"The {nameof(ToggleComponentsInPlacementMode)} expects a IEntity amongst its parents. Disabling.");
                enabled = false;
            }

            SetEnabled(enabledStateDuringPlacementMode);
        }

        private void Update()
        {
            if (_entity.EntityId <= 0)
            {
                return;
            }

            SetEnabled(!enabledStateDuringPlacementMode);
            Destroy(this);
        }

        private void SetEnabled(bool isEnabled)
        {
            foreach (var r in renderersToToggle)
            {
                r.enabled = isEnabled;
            }

            foreach (var c in componentsToToggle)
            {
                c.enabled = isEnabled;
            }

            foreach (var p in particlesToToggle)
            {
                if (isEnabled)
                {
                    p.Play(true);
                }
                else
                {
                    p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }
    }
}