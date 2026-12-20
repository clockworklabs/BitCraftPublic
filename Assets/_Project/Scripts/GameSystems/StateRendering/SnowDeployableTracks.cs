using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using UnityEngine;
using UnityEngine.Rendering;

namespace BitCraft
{
    [Serializable]
    public sealed class DeployableSnowTrackProfile
    {
        public string name;
        [Tooltip("Matches DeployableDesc.ModelAddress, so tiers/skins can use different contact layouts.")]
        public string modelAddress;
        public bool enabled = true;
        public bool wheelTracks;
        [Range(1, 60)] public float lifetime = 3;
        [Range(0, 1)] public float strength = 0.65f;
        [Range(0.05f, 1)] public float groundTolerance = 0.5f;
        [Min(0.2f)] public float stepDistance = 1.5f;
        public Vector2 footprintSize = new Vector2(0.5f, 0.8f);
        [Tooltip("Local-space ground contact positions. For animals: front-left, front-right, rear-left, rear-right. For vehicles: one per wheel.")]
        public Vector3[] contacts = { new Vector3(-0.7f, 0, 1), new Vector3(0.7f, 0, 1), new Vector3(-0.7f, 0, -1), new Vector3(0.7f, 0, -1) };
        [Range(0.05f, 1)] public float wheelWidth = 0.28f;
        public bool driverFootprints = true;
        [Tooltip("Offset from the actual mounted character position, in vehicle-local directions. Zero follows the character standing in front of the vehicle.")]
        public Vector3 driverFootprintOffset;
    }

    [Serializable]
    public sealed class DeployableSnowTrackSettings
    {
        public bool enabled = true;
        [Range(10, 150)] public float drawDistance = 90;
        [Range(1, 32)] public int maximumTrackedDeployables = 16;
        public List<DeployableSnowTrackProfile> profiles = DefaultProfiles();
        public DeployableSnowTrackProfile otherAnimals = new DeployableSnowTrackProfile { name = "Other land mounts" };
        public DeployableSnowTrackProfile otherVehicles = new DeployableSnowTrackProfile { name = "Other land carts", wheelTracks = true,
            contacts = new[] { new Vector3(-2, 0, -1), new Vector3(2, 0, -1) } };

        public DeployableSnowTrackProfile Find(DeployableDesc desc)
        {
            if (profiles != null) foreach (var profile in profiles)
                if (profile != null && string.Equals(profile.modelAddress, desc.ModelAddress, StringComparison.Ordinal)) return profile;
            return desc.DeployableType == DeployableType.Cart ? otherVehicles : otherAnimals;
        }

        private static List<DeployableSnowTrackProfile> DefaultProfiles()
        {
            var profiles = new List<DeployableSnowTrackProfile>();
            void Animal(string name, string model, float halfWidth, float front, float back, Vector2 size)
            {
                profiles.Add(new DeployableSnowTrackProfile { name = name, modelAddress = "Vehicles/" + model, footprintSize = size,
                    contacts = new[] { new Vector3(-halfWidth,0,front), new Vector3(halfWidth,0,front), new Vector3(-halfWidth,0,back), new Vector3(halfWidth,0,back) } });
            }
            for (var tier = 1; tier <= 4; tier++) Animal("Nubi goat T" + tier, "GoatMountT" + tier, 0.65f, 1.1f, -1.1f, new Vector2(0.45f,0.65f));
            for (var tier = 1; tier <= 3; tier++) Animal("Equous T" + tier, "HorseMountT" + tier, 0.8f, 1.6f, -1.5f, new Vector2(0.55f,0.8f));
            Animal("Ox", "BisonMount", 1.2f, 1.8f, -1.6f, new Vector2(0.7f,0.95f));
            for (var tier = 1; tier <= 2; tier++) Animal("Cervus / deer T" + tier, "DeerMountT" + tier, 0.7f, 1.5f, -1.4f, new Vector2(0.5f,0.75f));
            Animal("Terrorbird", "TerrorbirdMount", 0.7f, 0, 0, new Vector2(0.65f,1));
            profiles[profiles.Count-1].contacts = new[] { new Vector3(-0.7f,0,0), new Vector3(0.7f,0,0) };
            // Wheel centres measured in the authored Cart and LargeCart prefabs' local spaces.
            profiles.Add(new DeployableSnowTrackProfile { name = "Cart (all tiers / trader cart)", modelAddress = "Vehicles/Cart", wheelTracks = true,
                contacts = new[] { new Vector3(-3.41f,0,-2.57957f), new Vector3(3.31f,0,-2.57957f) } });
            profiles.Add(new DeployableSnowTrackProfile { name = "Wagon (all tiers)", modelAddress = "Vehicles/LargeCart", wheelTracks = true, wheelWidth = 0.38f,
                contacts = new[] { new Vector3(-4.103f,0,0.02f), new Vector3(4.103f,0,0.02f), new Vector3(-4.758f,0,-6.7f), new Vector3(4.582f,0,-6.7f) } });
            profiles.Add(new DeployableSnowTrackProfile { name = "Rickshaw", modelAddress = "Vehicles/Rickshaw", wheelTracks = true,
                contacts = new[] { new Vector3(-2,0,-1), new Vector3(2,0,-1) } });
            return profiles;
        }
    }

    internal sealed class SnowDeployableTracks
    {
        private sealed class Tracker
        {
            public DeployableEntity entity;
            public Matrix4x4 matrix, wheelMatrix; // wheelMatrix: pose at the last wheel stamp
            public Vector3 driverPosition;
            public ulong driverId;
            public bool hasDriver, phase;
            public float hoofDistance, driverDistance;
        }
        private const float WheelStampDistance = 0.4f;
        private readonly SnowFootprintTrail marks = new SnowFootprintTrail(2048);
        private readonly Dictionary<ulong, Tracker> trackers = new Dictionary<ulong, Tracker>();
        private readonly List<DeployableEntity> candidates = new List<DeployableEntity>();
        private readonly List<ulong> remove = new List<ulong>();
        private readonly HashSet<ulong> selected = new HashSet<ulong>();
        private float nextSelection;
        private uint dimension;
        private int budget;

        public void Update(GlobalSnowController snow)
        {
            var manager = MainSceneController.Shared != null ? MainSceneController.Shared.VisibleEntityManager : null;
            if (!snow.deployableFootprints.enabled || snow.coverage <= 0 || manager == null || MainSceneController.Shared.HexTerrain == null || Player.Local == null)
            { Clear(); return; }
            if (dimension != Dimensions.CurrentDimensionId)
            { dimension = Dimensions.CurrentDimensionId; Clear(); }
            if (Time.unscaledTime >= nextSelection)
            {
                nextSelection = Time.unscaledTime + 0.5f;
                candidates.Clear(); selected.Clear();
                var center = Player.Local.transform.position;
                var radius = Mathf.Clamp(snow.deployableFootprints.drawDistance, 10, 150);
                foreach (var entity in manager.Deployables.Values)
                {
                    if (entity == null || !entity.isActiveAndEnabled || (entity.transform.position-center).sqrMagnitude > radius*radius) continue;
                    var desc = entity.Description;
                    if (desc != null && desc.PlaceableOnLand && (desc.DeployableType == DeployableType.Cart || desc.DeployableType == DeployableType.Mount)) candidates.Add(entity);
                }
                candidates.Sort((a,b) => (a.transform.position-center).sqrMagnitude.CompareTo((b.transform.position-center).sqrMagnitude));
                var limit = Mathf.Min(candidates.Count, Mathf.Clamp(snow.deployableFootprints.maximumTrackedDeployables,1,32));
                for (var i=0; i<limit; i++) selected.Add(candidates[i].EntityId);
                remove.Clear();
                foreach (var pair in trackers) if (!selected.Contains(pair.Key)) remove.Add(pair.Key);
                foreach (var id in remove) trackers.Remove(id);
                for (var i=0; i<limit; i++)
                {
                    var entity = candidates[i];
                    if (!trackers.TryGetValue(entity.EntityId, out var tracker) || tracker.entity != entity)
                        trackers[entity.EntityId] = new Tracker { entity=entity, matrix=entity.transform.localToWorldMatrix, wheelMatrix=entity.transform.localToWorldMatrix };
                }
            }
            budget = 128; // Hard per-frame stamping limit, shared by all nearby deployables.
            foreach (var tracker in trackers.Values)
            {
                var entity = tracker.entity;
                if (entity == null || !entity.isActiveAndEnabled) continue;
                var desc = entity.Description;
                if (desc == null) continue;
                var profile = snow.deployableFootprints.Find(desc);
                var matrix = entity.transform.localToWorldMatrix;
                var oldPosition = tracker.matrix.MultiplyPoint3x4(Vector3.zero);
                var position = matrix.MultiplyPoint3x4(Vector3.zero);
                var delta = position - oldPosition; delta.y = 0;
                var distance = delta.magnitude;
                Player driver = null;
                if (entity.DriverEntityId != 0) manager.Players.TryGetValue(entity.DriverEntityId, out driver);
                if (Player.Local.EntityId == entity.DriverEntityId) driver = Player.Local;
                var driverOffset = matrix.MultiplyVector(profile != null ? profile.driverFootprintOffset : Vector3.zero);
                var driverPosition = driver != null ? driver.transform.position + driverOffset : position;
                driverPosition.y = position.y + driverOffset.y;
                var holdWheelOrigin = false;
                if (profile != null && profile.enabled && distance <= 12 && budget > 0)
                {
                    var contacts = profile.contacts;
                    if (profile.wheelTracks)
                    {
                        // Stamp once the wheels have rolled a short way, not every frame, so the number of
                        // marks (and trail mesh rebuilds) doesn't scale with frame rate.
                        var rolled = 0f;
                        if (contacts != null) foreach (var contact in contacts)
                        {
                            var step = matrix.MultiplyPoint3x4(contact) - tracker.wheelMatrix.MultiplyPoint3x4(contact); step.y = 0;
                            rolled = Mathf.Max(rolled, step.magnitude);
                        }
                        holdWheelOrigin = rolled < WheelStampDistance;
                        if (!holdWheelOrigin && contacts != null) foreach (var contact in contacts)
                        {
                            var from = tracker.wheelMatrix.MultiplyPoint3x4(contact);
                            var to = matrix.MultiplyPoint3x4(contact);
                            var movement = to-from; movement.y=0;
                            var length = movement.magnitude;
                            if (length < 0.01f || length > 12) continue;
                            // Split large updates so slopes and turns remain ground-aligned.
                            var sections = Mathf.Clamp(Mathf.CeilToInt(length/0.75f),1,8);
                            for(var section=0; section<sections; section++)
                                Stamp(Vector3.Lerp(from,to,(section+0.5f)/sections), movement.normalized,
                                    new Vector2(profile.wheelWidth,length/sections+0.025f), profile, true, snow);
                        }
                    }
                    else if (distance > 0.0001f && contacts != null)
                    {
                        var spacing = Mathf.Max(0.2f, profile.stepDistance);
                        tracker.hoofDistance += distance;
                        var emitted=0;
                        while(tracker.hoofDistance >= spacing && emitted++ < 4 && budget>0)
                        {
                            tracker.hoofDistance -= spacing;
                            var t = 1 - Mathf.Clamp01(tracker.hoofDistance/distance);
                            for(var foot=0; foot<contacts.Length; foot++)
                            {
                                var phase = contacts.Length == 2 ? foot == 0 : foot == 0 || foot == 3;
                                if (phase != tracker.phase) continue;
                                Stamp(Vector3.Lerp(tracker.matrix.MultiplyPoint3x4(contacts[foot]),matrix.MultiplyPoint3x4(contacts[foot]),t),delta.normalized,profile.footprintSize,profile,false,snow);
                            }
                            tracker.phase = !tracker.phase;
                        }
                        tracker.hoofDistance = Mathf.Min(tracker.hoofDistance,spacing);
                    }
                    if (profile.wheelTracks && profile.driverFootprints && driver != null && tracker.hasDriver && tracker.driverId == entity.DriverEntityId)
                    {
                        var movement=driverPosition-tracker.driverPosition; movement.y=0;
                        var length=movement.magnitude;
                        if(length>0.0001f && length<=12)
                        {
                            var spacing=Mathf.Max(0.2f,snow.footprintStepDistance);
                            tracker.driverDistance += length;
                            var emitted=0;
                            while(tracker.driverDistance>=spacing && emitted++<4 && budget>0)
                            {
                                tracker.driverDistance-=spacing;
                                var direction=movement/length;
                                var right=Vector3.Cross(Vector3.up,direction);
                                var point=Vector3.Lerp(tracker.driverPosition,driverPosition,1-Mathf.Clamp01(tracker.driverDistance/length));
                                point+=right*(tracker.phase ? -snow.footprintFootSeparation : snow.footprintFootSeparation);
                                if (snow.leaveFootprints)
                                {
                                    budget--;
                                    marks.Stamp(point,direction,snow.footprintSize,snow.footprintLifetime,snow.footprintStrength,snow.footprintGroundTolerance,false,snow);
                                }
                                tracker.phase=!tracker.phase;
                            }
                            tracker.driverDistance=Mathf.Min(tracker.driverDistance,spacing);
                        }
                        else if(length>12) tracker.driverDistance=0;
                    }
                }
                else { tracker.hoofDistance=tracker.driverDistance=0; }
                tracker.matrix=matrix; if (!holdWheelOrigin) tracker.wheelMatrix=matrix; tracker.driverPosition=driverPosition; tracker.hasDriver=driver!=null; tracker.driverId=entity.DriverEntityId;
            }
        }
        private void Stamp(Vector3 point, Vector3 direction, Vector2 size, DeployableSnowTrackProfile profile, bool wheel, GlobalSnowController snow)
        {
            if (budget-- <= 0) return;
            marks.Stamp(point,direction,size,profile.lifetime,profile.strength,profile.groundTolerance,wheel,snow);
        }
        public void Draw(CommandBuffer cmd,Material material,GlobalSnowController snow) => marks.Draw(cmd,material,snow,snow.deployableFootprints.enabled);
        public void ShiftOrigin(Vector3 delta)
        {
            marks.ShiftOrigin(delta);
            foreach(var tracker in trackers.Values)
            { tracker.matrix.m03+=delta.x; tracker.matrix.m13+=delta.y; tracker.matrix.m23+=delta.z;
              tracker.wheelMatrix.m03+=delta.x; tracker.wheelMatrix.m13+=delta.y; tracker.wheelMatrix.m23+=delta.z; tracker.driverPosition+=delta; }
        }
        public void Dispose() { marks.Dispose(); trackers.Clear(); }
        public void Clear() { marks.Clear(); trackers.Clear(); nextSelection = 0; }
    }
}
