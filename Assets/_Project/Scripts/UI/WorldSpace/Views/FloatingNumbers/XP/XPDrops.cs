using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class XPDrops : RishElement, IMountingListener
    {
        private List<Drop> Drops { get; } = new();
        private ulong NextDropId { get; set; }

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.ExperienceState.OnUpdate += Sappy.ExperienceState_OnUpdate;
            BackgroundModeManager.Toggled += OnBackgroundModeToggled;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.ExperienceState.OnUpdate -= Sappy.ExperienceState_OnUpdate;
            BackgroundModeManager.Toggled -= OnBackgroundModeToggled;
            Drops.Clear();
        }

        protected override Element Render()
        {
            var children = new Children();
            for (int i = 0, n = Drops.Count; i < n; i++)
            {
                var drop = Drops[i];

                if (!SkillDesc.TryGet(drop.skillId, out var skill)) continue;

                children.Add(XPDrop.Create(
                    key: drop.id,
                    id: drop.id,
                    position: i,
                    icon: skill.IconAssetName,
                    value: drop.value,
                    onExpiration: Sappy.Remove));
            }

            return Div.Create(
                name: "xp-drops",
                className: "text-white",
                children: children);
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, ExperienceState>.UpdateEventHandler))]
        private void ExperienceState_OnUpdate(EventContext dbEvent, ExperienceState oldState, ExperienceState newState)
        {
            if (BackgroundModeManager.IsEnabled) return;
            if (newState.EntityId != Player.LocalEntityId) return;

            // Don't show XP numbers for deployable movement
            if (dbEvent.Event is SpacetimeDB.Event<Reducer>.Reducer reducer && reducer.ReducerEvent.Reducer is Reducer.DeployableMove)
            {
                return;
            }

            var oldStacks = oldState.ExperienceStacks;
            var newStacks = newState.ExperienceStacks;
            for (int i = 0, n = newStacks.Count; i < n; i++)
            {
                var oldXp = oldStacks[i];
                var newXp = newStacks[i];

                if (oldXp.Quantity >= newXp.Quantity)
                {
                    continue;
                }

                Add(new Drop
                {
                    skillId = newXp.SkillId,
                    value = newXp.Quantity - oldXp.Quantity
                });
            }
        }

        private void Add(Drop drop)
        {
            drop.id = ++NextDropId;

            Drops.Insert(0, drop);

            Dirty();
        }

        [SapTarget]
        private void Remove(ulong id)
        {
            var index = Drops.FindIndex(drop => drop.id == id);
            if (index < 0) return;

            Drops.RemoveAt(index);

            Dirty();
        }

        private void OnBackgroundModeToggled(bool isEnabled)
        {
            if (!isEnabled || Drops.Count == 0) return;

            // World-space UI does not step in background mode, so new drops cannot start their expiry timers.
            Drops.Clear();
            Dirty();
        }

        private struct Drop
        {
            public ulong id;
            public int skillId;
            public int value;
        }
    }
}
