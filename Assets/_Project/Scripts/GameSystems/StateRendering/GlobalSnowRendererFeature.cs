using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Experimental.Rendering;

namespace BitCraft
{
    public sealed class GlobalSnowRendererFeature : ScriptableRendererFeature
    {
        [SerializeField] private Shader coverageShader;
        private Material material;
        private SnowPass pass;
        private FogPass fogPass;
        private static readonly int LightingId = Shader.PropertyToID("_SnowLighting");

        private static void SetLighting(Material target, GlobalSnowController snow)
        {
            if (!Application.isPlaying) snow.UpdateSnowSurfaceGlobals();
            target.SetVector(LightingId, new Vector4(snow.minimumSnowBrightness, snow.snowBrightness, snow.fogLightingResponse, 0));
        }

        public override void Create()
        {
            pass?.Dispose();
            CoreUtils.Destroy(material);
            pass = null;
            fogPass = null;
            if (coverageShader == null) return;
            material = CoreUtils.CreateEngineMaterial(coverageShader);
            pass = new SnowPass(material);
            fogPass = new FogPass(material);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            var snow = GlobalSnowController.Active;
            if (snow == null || pass == null) return;
            // World-map mode reuses the gameplay camera, so camera identity alone is insufficient.
            if (!GlobalSnowController.WeatherVisible) return;
            var cameraData = renderingData.cameraData;
            if (cameraData.renderType == CameraRenderType.Overlay) return;
            if (cameraData.isSceneViewCamera)
            {
                if (!snow.previewInSceneView) return;
            }
            else if (cameraData.camera != snow.WorldCamera || cameraData.cameraType != CameraType.Game) return;
            if (snow.coverage > 0) renderer.EnqueuePass(pass);
            if (snow.fogDensity > 0 && snow.fogMaxOpacity > 0) renderer.EnqueuePass(fogPass);
        }

        protected override void Dispose(bool disposing)
        {
            pass?.Dispose();
            CoreUtils.Destroy(material);
        }

        private sealed class SnowPass : ScriptableRenderPass
        {
            private readonly Material material;
            private readonly ProfilingSampler sampler = new ProfilingSampler("Global Snow Cover");
            private static readonly int SettingsId = Shader.PropertyToID("_SnowSettings");
            private static readonly int DistanceId = Shader.PropertyToID("_SnowDistance");
            private static readonly int ExclusionId = Shader.PropertyToID("_SnowExclusionMask");
            private RTHandle exclusionMask;
            private readonly Plane[] planes = new Plane[6];
            // Actors draw an override material, so any pass that selects them works, including untagged Shader Graph
            // passes (SRPDefaultUnlit). A shader with several of these passes writes the mask more than once, harmlessly.
            private static readonly System.Collections.Generic.List<ShaderTagId> ActorTags = new()
            {
                new ShaderTagId("UniversalForward"),
                new ShaderTagId("UniversalForwardOnly"),
                new ShaderTagId("SRPDefaultUnlit"),
            };

            public SnowPass(Material material)
            {
                this.material = material;
                // After opaque depth is copied, before water, particles, and other transparencies.
                renderPassEvent = (RenderPassEvent)((int)RenderPassEvent.BeforeRenderingTransparents - 1);
                ConfigureInput(ScriptableRenderPassInput.Depth);
            }

            public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
            {
                var desc = renderingData.cameraData.cameraTargetDescriptor;
                desc.depthBufferBits = 0;
                desc.msaaSamples = 1;
                desc.graphicsFormat = GraphicsFormat.R8_UNorm;
                RenderingUtils.ReAllocateIfNeeded(ref exclusionMask, desc, FilterMode.Point, TextureWrapMode.Clamp,
                    name: "_SnowExclusionMask");
                ConfigureTarget(renderingData.cameraData.renderer.cameraColorTargetHandle, renderingData.cameraData.renderer.cameraDepthTargetHandle);
            }

            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                var snow = GlobalSnowController.Active;
                if (snow == null || !GlobalSnowController.WeatherVisible) return;
                SetLighting(material, snow);
                material.SetVector(SettingsId, new Vector4(snow.coverage, snow.minimumUpNormal, Mathf.Max(0.01f, snow.slopeSoftness), 0));
                material.SetFloat(DistanceId, Mathf.Max(1, snow.drawDistance));
                CoreUtils.SetKeyword(material, "_SNOW_FAST_NORMALS", snow.fastNormals);
                CoreUtils.SetKeyword(material, "_SNOW_SHADOWS", snow.receiveShadows);
                var cmd = CommandBufferPool.Get();
                using (new ProfilingScope(cmd, sampler))
                {
                    // Snow-free resources and terrain grass write a stencil bit from their own forward pass, which the
                    // snow coat tests, so they need no draws here. Actors (Shader Graph materials without that stencil
                    // property) and the few renderers whose shaders lack it are drawn into an R8 mask instead.
                    var camera = renderingData.cameraData.camera;
                    var hasActors = snow.ExcludedActorRendererCount > 0;
                    var hasFallbacks = snow.ExcludedMeshes.Count > 0;
                    if (hasActors || hasFallbacks)
                    {
                        CoreUtils.SetRenderTarget(cmd, exclusionMask, ClearFlag.Color, Color.black);
                        if (hasActors)
                        {
                            // One DrawRenderers call over the camera's cull results, filtered on the actor exclusion
                            // layer, with the mask pass as an override material (the approach outlines use).
                            context.ExecuteCommandBuffer(cmd);
                            cmd.Clear();
                            var actorDrawing = CreateDrawingSettings(ActorTags, ref renderingData, SortingCriteria.CommonOpaque);
                            actorDrawing.overrideMaterial = material;
                            actorDrawing.overrideMaterialPassIndex = 1;
                            var actorFiltering = new FilteringSettings(RenderQueueRange.all, camera.cullingMask,
                                GlobalSnowController.ActorExclusionRenderingLayer);
                            context.DrawRenderers(renderingData.cullResults, ref actorDrawing, ref actorFiltering);
                        }

                        if (hasFallbacks) GeometryUtility.CalculateFrustumPlanes(camera, planes);
                        foreach (var mesh in snow.ExcludedMeshes)
                        {
                            var renderer = mesh.renderer;
                            if (renderer == null || !renderer.enabled || renderer.forceRenderingOff || !renderer.gameObject.activeInHierarchy
                                || (camera.cullingMask & (1 << renderer.gameObject.layer)) == 0
                                || !GeometryUtility.TestPlanesAABB(planes, renderer.bounds)) continue;
                            for (var subMesh = mesh.subMeshStart; subMesh < mesh.subMeshStart + mesh.subMeshCount; subMesh++)
                                cmd.DrawRenderer(renderer, material, subMesh, 1);
                        }
                        cmd.SetGlobalTexture(ExclusionId, exclusionMask.nameID);
                    }
                    else cmd.SetGlobalTexture(ExclusionId, Texture2D.blackTexture);
                    CoreUtils.SetRenderTarget(cmd, renderingData.cameraData.renderer.cameraColorTargetHandle,
                        renderingData.cameraData.renderer.cameraDepthTargetHandle);
                    cmd.DrawProcedural(Matrix4x4.identity, material, 0, MeshTopology.Triangles, 3);
                    snow.Footprints?.Draw(cmd, material, snow, snow.leaveFootprints);
                    snow.DeployableTracks?.Draw(cmd, material, snow);
                }
                context.ExecuteCommandBuffer(cmd);
                CommandBufferPool.Release(cmd);
            }

            public void Dispose() { exclusionMask?.Release(); }
        }

        private sealed class FogPass : ScriptableRenderPass
        {
            private readonly Material material;
            private readonly ProfilingSampler sampler = new ProfilingSampler("Winter Distance Fog");
            private static readonly int ColorId = Shader.PropertyToID("_WinterFogColor");
            private static readonly int SettingsId = Shader.PropertyToID("_WinterFogSettings");
            private static readonly int CenterId = Shader.PropertyToID("_WinterFogCenter");

            public FogPass(Material material)
            {
                this.material = material;
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
                ConfigureInput(ScriptableRenderPassInput.Depth);
            }

            public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
                => ConfigureTarget(renderingData.cameraData.renderer.cameraColorTargetHandle);

            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                var snow = GlobalSnowController.Active;
                if (snow == null || !GlobalSnowController.WeatherVisible) return;
                SetLighting(material, snow);
                material.SetColor(ColorId, snow.fogColor);
                material.SetVector(SettingsId, new Vector4(snow.fogStartDistance, snow.fogDensity, snow.fogMaxOpacity, 0));
                material.SetVector(CenterId, snow.WeatherCenter);
                var cmd = CommandBufferPool.Get();
                using (new ProfilingScope(cmd, sampler))
                    cmd.DrawProcedural(Matrix4x4.identity, material, 2, MeshTopology.Triangles, 3);
                context.ExecuteCommandBuffer(cmd);
                CommandBufferPool.Release(cmd);
            }
        }
    }
}
