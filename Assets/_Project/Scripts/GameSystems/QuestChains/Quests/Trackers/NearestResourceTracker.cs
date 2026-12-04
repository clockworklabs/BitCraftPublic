using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;
using Debug = System.Diagnostics.Debug;

namespace BitCraft.Onboarding.New
{
    public class NearestResourceTracker : OnboardingQuestTracker
    {
        [SerializeField, Required]
        private List<Resource> resources;

        [SerializeField, InfoBox("The name displayed on the minimap, leave blank to use the resource's name.")]
        private string trackerName;

        public override void Activate()
        {
            SetTarget(null);
            Player.Local.OnPlayerLargeTileChanged += OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.ResourceState.OnInsert += ResourceStateOnInsert;
            SpacetimeService.conn.Db.ResourceState.OnDelete += ResourceStateOnDelete;
            DetermineNearestResource();
        }

        public override void Deactivate()
        {
            Player.Local.OnPlayerLargeTileChanged -= OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.ResourceState.OnInsert -= ResourceStateOnInsert;
            SpacetimeService.conn.Db.ResourceState.OnDelete -= ResourceStateOnDelete;
        }

        private void DetermineNearestResource()
        {
            SetTarget(FindNearestLocalResource());
        }

        private QuestTrackTarget? FindNearestLocalResource()
        {
            ulong nearestId = 0;
            Resource nearestResource = null;
            var nearestDist = int.MaxValue;
            var nearestCoord = new SmallHexTile();

            foreach (var target in resources)
            {
                foreach (var r in SpacetimeService.conn.Db.ResourceState.ResourceId.Filter(target.id))
                {
                    var location = LocationState.Get(r.EntityId);
                    if (location == null)
                    {
                        continue;
                    }

                    var dist = Player.Local.SmallHexTileCoordinates.DistanceTo(location.SmallHexTileCoordinates);
                    if (dist >= nearestDist)
                    {
                        continue;
                    }

                    nearestId = r.EntityId;
                    nearestResource = target;
                    nearestDist = dist;
                    nearestCoord = location.SmallHexTileCoordinates;
                }
            }

            if (nearestId == 0)
            {
                return null;
            }

            return new QuestTrackTarget
            {
                EntityId = nearestId,
                CenterLocation = nearestCoord,
                EntityName = string.IsNullOrWhiteSpace(trackerName) ? nearestResource.DisplayName : trackerName
            };
        }

        private void ResourceStateOnInsert(EventContext dbEvent, ResourceState insertedvalue)
        {
            var isCorrectResource = resources.Any(r => r.id == insertedvalue.ResourceId);
            if (!isCorrectResource)
            {
                return;
            }

            DetermineNearestResource();
        }

        private void ResourceStateOnDelete(EventContext dbEvent, ResourceState deletedvalue)
        {
            if (deletedvalue.EntityId != 0 && TrackedTarget != null &&
                TrackedTarget.Value.EntityId == deletedvalue.EntityId)
            {
                DetermineNearestResource();
            }
        }

        private void OnPlayerLargeTileChanged(Player player, LargeHexTile prevTile, LargeHexTile newTile)
        {
            DetermineNearestResource();
        }
    }
}
