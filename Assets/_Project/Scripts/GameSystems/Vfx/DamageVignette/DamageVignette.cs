using System;
using System.Collections;
using System.Collections.Generic;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft
{
    public class DamageVignette : MonoBehaviour
    {
        [SerializeField]
        private float persistDuration = 3.0f;

        [SerializeField]
        private float fadeDuration = 1.0f;

        private static readonly int DamageVignettePropId = Shader.PropertyToID("_DamageVignette");

        private void Start()
        {
            SpacetimeService.OnConnect += OnConnect;
            Shader.SetGlobalFloat(DamageVignettePropId, 0.0f);
        }

        private void OnDestroy()
        {
            Shader.SetGlobalFloat(DamageVignettePropId, 0.0f);
        }

        private void OnConnect(DbConnection connection, Identity identity, string arg3)
        {
            SpacetimeService.conn.Db.HealthState.OnUpdate += OnHealthUpdate;
            SpacetimeService.OnConnect -= OnConnect;
        }

        private void OnHealthUpdate(EventContext context, HealthState oldrow, HealthState newrow)
        {
            if (newrow.EntityId != Player.LocalEntityId)
            {
                return;
            }

            if (newrow.Health >= oldrow.Health)
            {
                return;
            }

            OnDamageTaken();
        }

        [Button]
        private void OnDamageTaken()
        {
            StopAllCoroutines();
            StartCoroutine(DamageAnim());
        }

        private IEnumerator DamageAnim()
        {
            Shader.SetGlobalFloat(DamageVignettePropId, 1.0f);

            yield return new WaitForSeconds(persistDuration);

            var elapsed = 0f;

            while (elapsed < fadeDuration)
            {
                var a = elapsed / fadeDuration;
                Shader.SetGlobalFloat(DamageVignettePropId, 1.0f - a);

                yield return null;
                elapsed += Time.deltaTime;
            }

            Shader.SetGlobalFloat(DamageVignettePropId, 0.0f);
        }
    }
}