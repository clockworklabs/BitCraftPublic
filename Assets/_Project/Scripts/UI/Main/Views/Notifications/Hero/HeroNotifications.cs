using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class HeroNotifications : RishElement<HeroNotificationsProps>, IMountingListener
    {
        private Queue<NotificationDetails> Queue { get; } = new();

        private HashSet<int> UnclaimableAchievements { get; } = new();

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.ExperienceState.OnUpdate += OnExperienceUpdate;
            SpacetimeService.conn.Db.KnowledgeItemState.OnUpdate += OnItemDiscoveriesUpdate;
            SpacetimeService.conn.Db.KnowledgeCargoState.OnUpdate += OnCargoDiscoveriesUpdate;
            SpacetimeService.conn.Db.KnowledgeResourceState.OnUpdate += OnResourceDiscoveriesUpdate;
            SpacetimeService.conn.Db.KnowledgeCraftState.OnUpdate += OnCraftingDiscoveriesUpdate;
            PopulateAchievements();
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.ExperienceState.OnUpdate -= OnExperienceUpdate;
            SpacetimeService.conn.Db.KnowledgeItemState.OnUpdate -= OnItemDiscoveriesUpdate;
            SpacetimeService.conn.Db.KnowledgeCargoState.OnUpdate -= OnCargoDiscoveriesUpdate;
            SpacetimeService.conn.Db.KnowledgeResourceState.OnUpdate -= OnResourceDiscoveriesUpdate;
            SpacetimeService.conn.Db.KnowledgeCraftState.OnUpdate -= OnCraftingDiscoveriesUpdate;
        }

        protected override Element Render()
        {
            if (!Props.visible || !Queue.TryPeek(out var notification)) return Element.Null;

            return Notification.Create(
                key: notification.key,
                icon: notification.icon,
                title: notification.title,
                text: notification.text,
                onExpiration: Dequeue,
                onDismiss: Dequeue); // In the future we might want to call Dismiss (and clear the queue) when pressing the button
        }

        private void OnExperienceUpdate(EventContext dbEvent, ExperienceState oldValue, ExperienceState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId) return;

            var oldStacks = oldValue.ExperienceStacks;
            var newStacks = newValue.ExperienceStacks;
            for (int i = 0, n = newStacks.Count; i < n; i++)
            {
                var newXp = newStacks[i];
                var newLevel = newXp.Level;

                if (oldStacks[i].Level >= newLevel || !SkillDesc.TryGet(newXp.SkillId, out var skill))
                {
                    continue;
                }

                Enqueue(skill.IconAssetName, skill.Name, $"Level {{0}}|~{newLevel}");
            }

            UpdateAchievements();
        }

        private void OnItemDiscoveriesUpdate(EventContext dbEvent, KnowledgeItemState oldValue, KnowledgeItemState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId) return;

            UpdateAchievements();
        }
        private void OnCargoDiscoveriesUpdate(EventContext dbEvent, KnowledgeCargoState oldValue, KnowledgeCargoState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId) return;

            UpdateAchievements();
        }
        private void OnResourceDiscoveriesUpdate(EventContext dbEvent, KnowledgeResourceState oldValue, KnowledgeResourceState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId) return;

            UpdateAchievements();
        }
        private void OnCraftingDiscoveriesUpdate(EventContext dbEvent, KnowledgeCraftState oldValue, KnowledgeCraftState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId) return;

            UpdateAchievements();
        }

        private void PopulateAchievements()
        {
            if (!KnowledgeAchievementState.TryGet(Player.LocalEntityId, out var knowledgeAchievement)) return;

            foreach (var entry in knowledgeAchievement.Entries)
            {
                if (entry.State == KnowledgeState.Acquired || !AchievementDesc.TryGet(entry.Id, out var achievement) || achievement.GetCompletion() >= 1)
                {
                    continue;
                }

                UnclaimableAchievements.Add(entry.Id);
            }
        }
        private void UpdateAchievements()
        {
            if (!KnowledgeAchievementState.TryGet(Player.LocalEntityId, out var knowledgeAchievement)) return;

            foreach (var entry in knowledgeAchievement.Entries)
            {
                var achievementId = entry.Id;
                if (!UnclaimableAchievements.Contains(achievementId) || !AchievementDesc.TryGet(achievementId, out var achievement) || achievement.GetCompletion() < 1)
                {
                    continue;
                }

                Enqueue(string.Empty, "Achievement Completed", achievement.Name);

                UnclaimableAchievements.Remove(achievementId);
            }
        }

        private void Enqueue(string icon, string title, string text)
        {
            var key = Queue.TryPeek(out var prevNotification) ? prevNotification.key + (ulong)Queue.Count : 1;

            var notification = new NotificationDetails
            {
                icon = icon,
                title = title,
                text = text,
                key = key
            };

            Queue.Enqueue(notification);

            if (Queue.Count == 1)
            {
                Dirty();
            }
        }

        private void Dequeue()
        {
            if (!Queue.TryDequeue(out _)) return;

            Dirty();
        }

        private void Dismiss()
        {
            if (Queue.Count <= 0) return;

            Queue.Clear();

            Dirty();
        }

        private struct NotificationDetails
        {
            public RishString icon;
            public RishString title;
            public RishString text;

            public ulong key;
        }
    }

    [RishValueType]
    public struct HeroNotificationsProps
    {
        public bool visible;
    }
}