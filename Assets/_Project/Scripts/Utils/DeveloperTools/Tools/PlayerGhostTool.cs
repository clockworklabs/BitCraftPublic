using System.Collections.Generic;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft.DeveloperTools
{
    public class PlayerGhostTool : IDeveloperTool
    {
        public bool IsEnabled { get; private set; }
        string IDeveloperTool.Name => nameof(PlayerGhostTool);
        KeyCode IDeveloperTool.Hotkey => KeyCode.F5;
        bool IDeveloperTool.MustEnableInSettings => true;

        private readonly GameObject _playerGhostPrefab;
        private readonly GameObject _enemyGhostPrefab;
        private readonly Dictionary<ulong, GameObject> EnemyGhosts = new();
        private int _toggleIndex;
        private GameObject _playerGhost;

        public PlayerGhostTool(GameObject playerGhostPrefab, GameObject enemyGhostPrefab)
        {
            _playerGhostPrefab = playerGhostPrefab;
            _enemyGhostPrefab = enemyGhostPrefab;
        }

        void IDeveloperTool.OnToggle()
        {
            _toggleIndex++;

            switch (_toggleIndex)
            {
                case 1:
                    IsEnabled = true;
                    EnablePlayerGhost();
                    break;
                case 2:
                    DisablePlayerGhost();
                    EnableEnemyGhosts();
                    break;
                case 3:
                    EnablePlayerGhost();
                    break;
                case 4:
                    IsEnabled = false;
                    DisablePlayerGhost();
                    DisableEnemyGhosts();
                    _toggleIndex = 0;
                    break;
            }
        }

        void IDeveloperTool.DoGUI()
        {
            var textSize = Mathf.RoundToInt(Screen.height * 0.85f / 35);
            GUI.Label(new Rect(10, 10, Screen.width, textSize), _toggleIndex switch
            {
                1 => "Player Ghost Enabled",
                2 => "Enemy Ghosts Enabled",
                3 => "Player Ghost + Enemy Ghosts Enabled",
            }, new GUIStyle
            {
                fontSize = textSize,
                normal = { textColor = Color.red }
            });
        }

        void IDeveloperTool.DoUpdate()
        {
        }

        #region Player Ghost

        private void EnablePlayerGhost()
        {
            if (_playerGhost == null)
            {
                _playerGhost = Object.Instantiate(_playerGhostPrefab);
                _playerGhost.name = "Player Ghost";
                _playerGhost.transform.localScale = new Vector3(3.5f, 3.5f, 3.5f);
            }

            _playerGhost.SetActive(true);

            SpacetimeService.conn.Db.PlayerMoveEvent.OnInsert += PlayerMoveEvent_OnInsert;
        }

        private void DisablePlayerGhost()
        {
            _playerGhost.SetActive(false);

            SpacetimeService.conn.Db.PlayerMoveEvent.OnInsert -= PlayerMoveEvent_OnInsert;
        }

        private void PlayerMoveEvent_OnInsert(EventContext _, PlayerMoveEvent moveEvent)
        {
            var actorId = moveEvent.ActorId;

            if (actorId != Player.LocalEntityId)
            {
                return;
            }

            var request = moveEvent.Request;

            var origin = TerrainChunks.PlayerSurfacePosition(request.Origin.Coordinates);
            var destination = TerrainChunks.PlayerSurfacePosition(request.Destination.Coordinates);
            var forward = (destination - origin).normalized;

            _playerGhost.transform.position = origin;

            if (forward != Vector3.zero)
            {
                _playerGhost.transform.rotation = Quaternion.LookRotation(-forward);
            }
        }

        #endregion

        #region Enemy Ghosts

        private void EnableEnemyGhosts()
        {
            foreach (var enemy in SpacetimeService.conn.Db.EnemyState.Iter())
            {
                CreateEnemyGhost(enemy);
            }

            SpacetimeService.conn.Db.EnemyState.OnInsert += EnemyState_OnInsert;
            SpacetimeService.conn.Db.EnemyMoveEvent.OnInsert += EnemyMoveEvent_OnInsert;
        }

        private void DisableEnemyGhosts()
        {
            foreach (var enemyGhost in EnemyGhosts.Values)
            {
                Object.Destroy(enemyGhost);
            }

            EnemyGhosts.Clear();
            SpacetimeService.conn.Db.EnemyState.OnInsert -= EnemyState_OnInsert;
            SpacetimeService.conn.Db.EnemyMoveEvent.OnInsert -= EnemyMoveEvent_OnInsert;
        }

        private void CreateEnemyGhost(EnemyState enemyState)
        {
            var mobileEntityState = MobileEntityState.Get(enemyState.EntityId);
            var elevation = TerrainChunks.GetElevation(mobileEntityState.Location.ParentSmallTile);
            var enemyGhost = Object.Instantiate(_enemyGhostPrefab);
            enemyGhost.name = "Enemy Ghost";
            enemyGhost.transform.localScale = new Vector3(3.5f, 3.5f, 3.5f);
            enemyGhost.transform.position = mobileEntityState.Location.ToCenterPosition(elevation);

            EnemyGhosts.Add(enemyState.EntityId, enemyGhost);
        }

        private void EnemyState_OnInsert(EventContext dbEvent, EnemyState insertedValue)
        {
            CreateEnemyGhost(insertedValue);
        }

        private void EnemyMoveEvent_OnInsert(EventContext _, EnemyMoveEvent moveEvent)
        {
            UpdateEnemyGhost(moveEvent.Request.EntityId, moveEvent.Request.Origin, moveEvent.Request.Destination);
        }

        private void UpdateEnemyGhost(ulong entityId, OffsetCoordinatesFloat originCoordinates, OffsetCoordinatesFloat destinationCoordinates)
        {
            if (!EnemyGhosts.TryGetValue(entityId, out var enemyGhost))
            {
                return;
            }

            var origin = TerrainChunks.PlayerSurfacePosition(originCoordinates.Coordinates);
            var destination = TerrainChunks.PlayerSurfacePosition(destinationCoordinates.Coordinates);
            var forward = (destination - origin).normalized;

            enemyGhost.transform.position = origin;

            if (forward != Vector3.zero)
            {
                enemyGhost.transform.rotation = Quaternion.LookRotation(forward);
            }
        }

        #endregion
    }
}