using UnityEngine;
using UnityEngine.Rendering;
using BitCraft.Spacetime;

namespace BitCraft
{
    /// <summary>Bounded, client-only walking impressions; one combined draw, no per-step objects.</summary>
    internal sealed class SnowFootprintTrail
    {
        private readonly int Capacity;
        private struct Step
        {
            public Vector3 position, right, forward, normal;
            public float born, lifetime, strength, kind, tolerance;
        }

        private readonly Step[] steps;
        private readonly Vector3[] vertices, normals;
        private readonly Vector2[] uvs, births;
        private readonly Vector3[] styles;
        private readonly int[] triangles;
        public SnowFootprintTrail(int capacity = 128)
        {
            Capacity = Mathf.Clamp(capacity, 128, 4096);
            steps = new Step[Capacity]; vertices = new Vector3[Capacity * 4]; normals = new Vector3[Capacity * 4];
            uvs = new Vector2[Capacity * 4]; births = new Vector2[Capacity * 4]; styles = new Vector3[Capacity * 4]; triangles = new int[Capacity * 6];
        }
        private Mesh mesh;
        private int count, next;
        private bool dirty, tracking, leftFoot;
        private uint dimension;
        private Vector3 previousPosition;
        private float distanceSinceStep, lastExpiryTime;
        private static readonly int SettingsId = Shader.PropertyToID("_SnowImprintSettings");

        public void Update(GlobalSnowController snow)
        {
            var player = Player.Local;
            var scene = MainSceneController.Shared;
            if (!snow.leaveFootprints || snow.coverage <= 0 || player == null || scene == null || scene.HexTerrain == null)
            {
                if (player == null || scene == null || scene.HexTerrain == null) Clear();
                else tracking = false;
                return;
            }
            var position = player.transform.position;
            var currentDimension = Dimensions.CurrentDimensionId;
            if (!tracking || dimension != currentDimension)
            {
                // Never carry impressions into another region/interior dimension.
                if (dimension != currentDimension) Clear();
                dimension = currentDimension;
                previousPosition = position;
                distanceSinceStep = 0;
                tracking = true;
                return;
            }

            var movement = position - previousPosition;
            previousPosition = position;
            var flatMovement = new Vector3(movement.x, 0, movement.z);
            var distance = flatMovement.magnitude;
            if (distance < 0.0001f) return;
            if (distance > 6 || player.IsSwimming || player.Deployable != null
                || (player.Animator != null && player.Animator.TraversalAnimator != null && player.Animator.TraversalAnimator.IsClimbing))
            {
                // Teleports, riding, swimming, and climbing do not produce walking tracks.
                distanceSinceStep = 0;
                return;
            }
            var spacing = Mathf.Max(0.2f, snow.footprintStepDistance);
            var direction = flatMovement / distance;
            var right = Vector3.Cross(Vector3.up, direction);
            distanceSinceStep += distance;
            var emitted = 0;
            while (distanceSinceStep >= spacing && emitted++ < 4)
            {
                distanceSinceStep -= spacing;
                var stepPosition = position - movement * (distanceSinceStep / distance);
                stepPosition += right * (leftFoot ? -snow.footprintFootSeparation : snow.footprintFootSeparation);
                if (Stamp(stepPosition, direction, snow.footprintSize, snow.footprintLifetime, snow.footprintStrength, snow.footprintGroundTolerance, false, snow))
                    leftFoot = !leftFoot;
            }
            // Bound work during frame stalls instead of catching up with an entire path.
            distanceSinceStep = Mathf.Min(distanceSinceStep, spacing);
        }

        internal static bool TryGround(Vector3 point, out Vector3 ground)
        {
            ground = default;
            if (GlobalSnowController.Active != null && GlobalSnowController.Active.GroundCoverageAt(point) < 0.5f) return false;
            if (PavedTileState.HasElementAtLocation(SmallHexTile.FromPosition(point, Dimensions.CurrentDimensionId))) return false;
            // HexTerrain.Raycast expands downward probes to sea level and samples discrete
            // elevations. Its returned point is unsuitable for a tightly depth-clipped decal.
            var xz = new Vector2(point.x, point.z);
            var elevation = HexTerrainUtil.GetPlayerSurfaceElevation(xz);
            var water = HexTerrainUtil.GetWaterLevel(xz);
            if (!float.IsNaN(elevation) && !float.IsInfinity(elevation)
                && water <= elevation + 0.05f && Mathf.Abs(elevation - point.y) < 1.25f)
            {
                ground = new Vector3(point.x, elevation, point.z);
                return true;
            }
            return false;
        }

        internal bool Stamp(Vector3 point, Vector3 direction, Vector2 size, float lifetime, float strength, float tolerance, bool wheel, GlobalSnowController snow)
        {
            if (!TryGround(point, out var ground)) return false;
            var normal = Vector3.up;
            // Use the same interpolated height samples as player movement, including slopes.
            if (TryGround(point + Vector3.right * 0.25f, out var x) && TryGround(point + Vector3.forward * 0.25f, out var z))
                normal = Vector3.Cross(z-ground, x-ground).normalized;
            if (normal.y <= snow.minimumUpNormal) return false;
            AddMark(ground, normal, Vector3.ProjectOnPlane(direction, normal).normalized, size, lifetime, strength, tolerance, wheel, snow);
            return true;
        }

        private void AddMark(Vector3 ground, Vector3 normal, Vector3 forward, Vector2 size, float lifetime, float strength, float tolerance, bool wheel, GlobalSnowController snow)
        {
            lifetime = Mathf.Clamp(lifetime, 1, 60);
            steps[next] = new Step
            {
                position = ground + normal * 0.04f + Vector3.up * snow.GeometrySurfaceLift(ground),
                right = Vector3.Cross(normal, forward) * Mathf.Max(0.02f, size.x), forward = forward * Mathf.Max(0.02f, size.y),
                normal = normal, born = Time.time, lifetime = lifetime, strength = Mathf.Clamp01(strength), kind = wheel ? 1 : 0, tolerance = tolerance
            };
            next = (next + 1) % Capacity; count = Mathf.Min(Capacity, count + 1);
            lastExpiryTime = Mathf.Max(lastExpiryTime, Time.time + lifetime);
            dirty = true;
        }

        internal void Clear()
        {
            count = next = 0; tracking = false; dirty = true; lastExpiryTime = 0;
        }

        public void ShiftOrigin(Vector3 delta)
        {
            previousPosition += delta;
            for (var i = 0; i < count; i++) steps[i].position += delta;
            dirty = true;
        }

        public void Draw(CommandBuffer cmd, Material material, GlobalSnowController snow, bool enabled = true)
        {
            if (!enabled || count == 0 || Time.time > lastExpiryTime) return;
            if (mesh == null)
            {
                mesh = new Mesh { name = "Snow Footprint Trail", hideFlags = HideFlags.DontSave };
                mesh.MarkDynamic();
                dirty = true;
            }
            if (dirty) RebuildMesh();
            material.SetVector(SettingsId, new Vector4(Time.time, 0, 0, 0));
            cmd.DrawMesh(mesh, Matrix4x4.identity, material, 0, 3);
        }

        private void RebuildMesh()
        {
            for (var i = 0; i < count; i++)
            {
                var step = steps[i];
                for (var corner = 0; corner < 4; corner++)
                {
                    var index = i * 4 + corner;
                    var uv = new Vector2(corner == 1 || corner == 2 ? 1 : 0, corner >= 2 ? 1 : 0);
                    vertices[index] = step.position + step.right * (uv.x - 0.5f) + step.forward * (uv.y - 0.5f);
                    normals[index] = step.normal;
                    uvs[index] = uv;
                    births[index] = new Vector2(step.born, step.lifetime);
                    styles[index] = new Vector3(step.strength, step.kind, step.tolerance);
                }
                var t = i * 6;
                var v = i * 4;
                triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1;
                triangles[t + 3] = v; triangles[t + 4] = v + 3; triangles[t + 5] = v + 2;
            }
            mesh.Clear();
            mesh.SetVertices(vertices, 0, count * 4);
            mesh.SetNormals(normals, 0, count * 4);
            mesh.SetUVs(0, uvs, 0, count * 4);
            mesh.SetUVs(1, births, 0, count * 4);
            mesh.SetUVs(2, styles, 0, count * 4);
            mesh.SetTriangles(triangles, 0, count * 6, 0, true);
            dirty = false;
        }

        public void Dispose()
        {
            if (mesh == null) return;
            if (Application.isPlaying) Object.Destroy(mesh);
            else Object.DestroyImmediate(mesh);
            mesh = null;
        }
    }
}
