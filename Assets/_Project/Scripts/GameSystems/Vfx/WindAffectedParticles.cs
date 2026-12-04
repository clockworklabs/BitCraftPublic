using System;
using System.Linq;
using UnityEngine;
using UnityEngine.VFX;

namespace BitCraft.VFX
{
    public class WindAffectedParticles : MonoBehaviour
    {
        private VisualEffect[] _vfxGraphs;

        private static int _windDirectionId = Shader.PropertyToID("WindDirection");

        private void Awake()
        {
            _vfxGraphs = GetComponentsInChildren<VisualEffect>()
                .Where(g => g.HasVector3(_windDirectionId)).ToArray();
        }

        private void Start()
        {
            if (_vfxGraphs == null || _vfxGraphs.Length == 0)
            {
                Destroy(this);
            }
        }

        private void Update()
        {
            UpdateWind();
        }

        private void UpdateWind()
        {
            if (!ServerTime.Initialized || _vfxGraphs == null || _vfxGraphs.Length == 0)
            {
                return;
            }

            var windDir = WindSystem.GetDirection(transform.position);
            foreach (var graph in _vfxGraphs)
            {
                graph.SetVector3(_windDirectionId, windDir);
            }
        }
    }
}