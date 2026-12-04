using UnityEngine;

namespace BitCraft
{
    public class Waterfall : MonoBehaviour
    {
        [SerializeField]
        private Transform scaleTransform;

        [SerializeField]
        private Transform middleTransform;

        [SerializeField]
        private Transform topTransform;

        [SerializeField]
        private MeshRenderer ripples;

        [SerializeField]
        private GameObject bigSplash;

        [SerializeField]
        private GameObject smallSplash;

        [SerializeField]
        private MeshRenderer[] foamRenderers;

        private const float TotalHeight = 6.43403f;
        private const float LowerMeshHeight = 5.0f;
        private const float UpperMeshHeight = TotalHeight - LowerMeshHeight;
        private static readonly int RandomSeedID = Shader.PropertyToID("_RandomSeed");

        private MaterialPropertyBlock _ripplesBlock;
        private MaterialPropertyBlock _foamBlock;

        public void Setup(float height)
        {
            SetupPropertyBlocks();
            ScaleToHeight(height);
            SetupSplash(height);
        }

        private void SetupPropertyBlocks()
        {
            _ripplesBlock ??= new MaterialPropertyBlock();
            _ripplesBlock.SetFloat(RandomSeedID, Random.value);
            ripples.SetPropertyBlock(_ripplesBlock);

            _foamBlock ??= new MaterialPropertyBlock();
            _foamBlock.SetFloat(RandomSeedID, Random.value);
            foreach (var foamRenderer in foamRenderers)
            {
                foamRenderer.SetPropertyBlock(_foamBlock);
            }
        }

        private void ScaleToHeight(float height)
        {
            float pivotHeight = height - UpperMeshHeight;
            float lowerMeshScale = pivotHeight / LowerMeshHeight;

            var scale = scaleTransform.localScale;
            scale.y = lowerMeshScale;
            scaleTransform.localScale = scale;

            Vector3 midPos = middleTransform.localPosition;
            midPos.y = pivotHeight;
            middleTransform.localPosition = midPos;

            Vector3 topPos = topTransform.localPosition;
            topPos.y = pivotHeight;
            topTransform.localPosition = topPos;
        }

        private void SetupSplash(float height)
        {
            var big = height > 15.0f;
            bigSplash.SetActive(big);
            smallSplash.SetActive(!big);
        }
    }
}