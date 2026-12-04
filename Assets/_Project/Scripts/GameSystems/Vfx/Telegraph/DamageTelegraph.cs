using System;
using System.Collections;
using System.Collections.Generic;
using BitCraft.Spacetime;
using BitCraft.VFX;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BitCraft
{
    public class DamageTelegraph : MonoBehaviour
    {
        private static readonly int FillPropId = Shader.PropertyToID("_FillValue");

        [SerializeField]
        private DecalProjector _decalProjector;

        private VfxInstance _inst;
        private Material _mat;
        private bool _setup;
        private ulong _followId;

        private const float MoveLerpPerFrame = 0.1f;

        public void PlayTelegraph(float time, float scale = 1, ulong followMobileEntityId = 0)
        {
            if (!_setup)
            {
                _mat = Instantiate(_decalProjector.material);
                _decalProjector.material = _mat;
                _inst = GetComponent<VfxInstance>();
                _setup = true;
            }

            _followId = followMobileEntityId;
            transform.localScale = new Vector3(scale, 1, scale);
            StopAllCoroutines();
            StartCoroutine(TelegraphCoroutine(time));
        }

        private void OnDestroy()
        {
            Destroy(_mat);
        }

        private IEnumerator TelegraphCoroutine(float time)
        {
            _mat.SetFloat(FillPropId, 0);

            var elapsed = 0f;
            while (elapsed < time)
            {
                LerpPosition();
                _mat.SetFloat(FillPropId, elapsed / time);
                elapsed += Time.deltaTime;
                yield return null;
            }
            _mat.SetFloat(FillPropId, 1);
            _inst.StopAndRelease();
        }

        private void LerpPosition()
        {
            if (_followId == 0)
            {
                return;
            }

            var state = SpacetimeService.conn?.Db.MobileEntityState.EntityId.Find(_followId);
            if (state == null)
            {
                return;
            }

            var pos = state.Location.ToCenterPosition(TerrainChunks.GetElevation(state.Location.ParentLargeTile));
            transform.position = Vector3.Lerp(transform.position, pos, MoveLerpPerFrame);
        }
    }
}