using System.Collections.Generic;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class NameTags : RishElement, IMountingListener
    {
        private HashSet<ulong> Players { get; } = new();
        private HashSet<ulong> Enemies { get; } = new();

        void IMountingListener.ElementDidMount()
        {
            VisibleEntityManager.OnPlayerSpawned += Sappy.OnPlayerSpawned;
            VisibleEntityManager.OnPlayerDespawning += Sappy.OnPlayerDespawning;
            VisibleEntityManager.OnEnemySpawned += Sappy.OnEnemySpawned;
            VisibleEntityManager.OnEnemyDespawned += Sappy.OnEnemyDespawned;
            Player.VisibilityChanged += Sappy.Player_OnVisibilityChanged;

            Setup();
        }

        void IMountingListener.ElementWillUnmount()
        {
            VisibleEntityManager.OnPlayerSpawned -= Sappy.OnPlayerSpawned;
            VisibleEntityManager.OnPlayerDespawning -= Sappy.OnPlayerDespawning;
            VisibleEntityManager.OnEnemySpawned -= Sappy.OnEnemySpawned;
            VisibleEntityManager.OnEnemyDespawned -= Sappy.OnEnemyDespawned;
            Player.VisibilityChanged -= Sappy.Player_OnVisibilityChanged;

            Players.Clear();
            Enemies.Clear();
        }

        protected override Element Render()
        {
            var children = new Children();
            foreach (var entityId in Players)
            {
                children.Add(PlayerNameTag.Create(
                    key: entityId,
                    entityId: entityId));
            }
            foreach (var entityId in Enemies)
            {
                children.Add(EnemyNameTag.Create(
                    key: entityId,
                    entityId: entityId));
            }

            return Div.Create(
                name: "name-tags",
                className: "absolute-fill",
                children: children);
        }

        [SapTarget]
        private void OnPlayerSpawned(Player player)
        {
            if (!player.IsInvisible)
            {
                AddPlayer(player.EntityId);
            }
        }

        [SapTarget]
        private void OnPlayerDespawning(Player player) => RemovePlayer(player.EntityId);

        [SapTarget]
        private void OnEnemySpawned(EnemyEntity enemy) => AddEnemy(enemy.EntityId);
        [SapTarget]
        private void OnEnemyDespawned(EnemyEntity enemy) => RemoveEnemy(enemy.EntityId);

        [SapTarget]
        private void Player_OnVisibilityChanged(Player player, bool isInvisible)
        {
            if (isInvisible)
            {
                RemovePlayer(player.EntityId);
                return;
            }

            AddPlayer(player.EntityId);
        }

        private void Setup()
        {
            foreach (var player in MainSceneController.Shared.VisibleEntityManager.Players.Values)
            {
                if (!player.IsInvisible)
                {
                    AddPlayer(player.EntityId);
                }
            }
            foreach (var enemy in MainSceneController.Shared.VisibleEntityManager.Enemies.Values)
            {
                AddEnemy(enemy.EntityId);
            }
        }

        private void AddPlayer(ulong entityId)
        {
            if (Players.Add(entityId))
            {
                Dirty();
            }
        }
        private void RemovePlayer(ulong entityId)
        {
            if (Players.Remove(entityId))
            {
                Dirty();
            }
        }

        private void AddEnemy(ulong entityId)
        {
            if (Enemies.Add(entityId))
            {
                Dirty();
            }
        }
        private void RemoveEnemy(ulong entityId)
        {
            if (Enemies.Remove(entityId))
            {
                Dirty();
            }
        }
    }
}