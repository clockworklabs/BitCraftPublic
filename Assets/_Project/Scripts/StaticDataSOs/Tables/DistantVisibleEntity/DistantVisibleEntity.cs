using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public class DistantVisibleEntity : StaticDataScriptableObject<DistantVisibleEntityDesc>
    {
        public EntityType entityType;

        [ShowIf("entityType", EntityType.Enemy)]
        public Enemy enemy;

        [ShowIf("entityType", EntityType.Building)]
        public Building building;

        [ShowIf("entityType", EntityType.Npc)]
        public Npc npc;

        [ShowIf("entityType", EntityType.Resource)]
        public Resource resource;

        public override string DisplayName => GetDescriptionName();

        public override Action<List<DistantVisibleEntityDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportDistantVisibleEntityDesc;
        }

        public override string GetStageReducer() => "stage_distant_visible_entity_desc";

        public override object GetPrimaryKey(DistantVisibleEntityDesc sat) => sat.Id;

        protected override DistantVisibleEntityDesc ToSats() => new()
        {
            Id = id,
            EntityType = entityType,
            DescriptionId = GetDescriptionId(),
        };

        private int GetDescriptionId() => entityType switch
        {
            EntityType.Enemy => enemy != null ? enemy.id : 0,
            EntityType.Building => building != null ? building.id : 0,
            EntityType.Npc => npc != null ? npc.id : 0,
            EntityType.Resource => resource != null ? resource.id : 0,
            _ => 0
        };

        private string GetDescriptionName() => entityType switch
        {
            EntityType.Enemy => enemy != null ? enemy.name : "null",
            EntityType.Building => building != null ? building.name : "null",
            EntityType.Npc => npc != null ? npc.name : "null",
            EntityType.Resource => resource != null ? resource.name : "null",
            _ => "null"
        };
    }
}