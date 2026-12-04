
using UnityEngine;

namespace BitCraft
{
    public static class T_ToolCommon
    {
        public static float GetHandleRadiusWorldAt(
            Vector3 worldPos,
            Camera cam,
            bool useScreenSpaceHandles,
            float handleWorldRadius,
            float handleScreenRadiusPixels,
            bool handlePixelSpaceCompensation,
            float handlePixelRadiusCompMultiplier,
            Vector2 handleRadiusWorldClamp,
            float scaleCompensation = 1f)
        {
            if (!useScreenSpaceHandles || !cam)
                return handleWorldRadius;

            var px = Mathf.Max(1f, handleScreenRadiusPixels);

            if (handlePixelSpaceCompensation && scaleCompensation > 0.0001f)
                px /= scaleCompensation;

            px *= Mathf.Max(0.0001f, handlePixelRadiusCompMultiplier);

            float worldRadius;
            if (cam.orthographic)
            {
                var mpp = (cam.orthographicSize * 2f) / Mathf.Max(1, cam.pixelHeight);
                worldRadius = px * mpp;
            }
            else
            {
                var depth = Mathf.Abs(Vector3.Dot(worldPos - cam.transform.position, cam.transform.forward));
                var mpp = 2f * depth * Mathf.Tan(Mathf.Deg2Rad * cam.fieldOfView * 0.5f) / Mathf.Max(1, cam.pixelHeight);
                worldRadius = px * mpp;
            }

            if (handleRadiusWorldClamp.x > 0 || handleRadiusWorldClamp.y > 0)
            {
                var minR = Mathf.Max(0.0001f, handleRadiusWorldClamp.x);
                var maxR = handleRadiusWorldClamp.y <= 0 ? float.PositiveInfinity : handleRadiusWorldClamp.y;
                worldRadius = Mathf.Clamp(worldRadius, minR, maxR);
            }

            return worldRadius;
        }

        public static float GetScaleCompensation(Transform scaleCompensationRoot)
        {
            if (scaleCompensationRoot == null) return 1f;
            var ls = scaleCompensationRoot.lossyScale;
            return Mathf.Max(0.0001f, (Mathf.Abs(ls.x) + Mathf.Abs(ls.z)) * 0.5f);
        }
    }
}