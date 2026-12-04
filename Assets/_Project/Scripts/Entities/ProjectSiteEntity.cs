using BitCraft.Spacetime;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft
{
    public class ProjectSiteEntity : IWorldSpaceTooltipProvider, IOutline
    {
        public static Dictionary<ulong, ProjectSiteEntity> VisibleProjectSites = new Dictionary<ulong, ProjectSiteEntity>(64);

        private ulong EntityId;
        private Vector3 Position;
        private string TooltipText;
        private Renderer[] Renderers;

        public bool OutlineRendersThroughGeometry => false;
        public Renderer[] GetRenderers() => Renderers;

        public int WorldSpaceTooltip_Priority => 50;

        public Vector3 WorldSpaceTooltip_Position => Position;

        public bool WorldSpaceTooltip_CanBeGrouped => false;
        public bool WorldSpaceTooltip_IsYourObject => false;

        public static void Create(ulong entityId)
        {
            var instance = new ProjectSiteEntity()
            {
                EntityId = entityId
            };
            VisibleProjectSites.Add(entityId, instance);

            ProjectSiteState ps = ProjectSiteState.Get(entityId);
            var recipe = SpacetimeService.conn.Db.ConstructionRecipeDesc.Id.Find(ps.ConstructionRecipeId);
            if (recipe == null)
            {
                return;
            }
            instance.TooltipText = recipe.Building.Name;

            var tile = GameState.Coordinates(entityId);
            var y = TerrainChunkState.GetSurfaceElevation(tile);
            instance.Position = tile.ToCenterPosition(y.Value);

            WorldSpaceTooltipManager.OnTooltipProviderSpawned(instance);
        }

        public static void SetOutlineRenderers(ulong entityId, Renderer renderer)
        {
            if (!VisibleProjectSites.TryGetValue(entityId, out var site))
                return;

            site.Renderers = new Renderer[] { renderer };
        }

        public static void Destroy(ulong entityId)
        {
            if (VisibleProjectSites.Remove(entityId, out var instance))
            {
                WorldSpaceTooltipManager.OnTooltipProviderDestroyed(instance);
            }
        }

        public string WorldSpaceTooltip_GetText()
        {
            return TooltipText;
        }
    }
}