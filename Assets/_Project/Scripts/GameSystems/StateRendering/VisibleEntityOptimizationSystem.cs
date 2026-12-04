using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace BitCraft
{
    public class VisibleEntityOptimizationSystem : MonoBehaviour
    {
        public float UpdateInterval = 5;
        public float CurrentTimeUpdate;

        public float DirtySettingsInterval = .5f;
        public float CurrentTimeDirtySettings;

        public bool DisableAnimators = true;
        public bool DisableShadows = true;

        private bool _settingsAreDirty;
        private bool _simplifyOffAndAllPlayersVisible; //prevents simplification iterations when simplify is not used

        public int MaxAnimatedCharactersOverride = -1;
        private void OnEnable()
        {
            UserPrefs.MaxAnimatedCharacters.OnDirty += OnSettingsDirty;
            UserPrefs.MaxVisibleCharacters.OnDirty += OnSettingsDirty;
            UserPrefs.SimplifyExcessCharacters.OnDirty += OnSettingsDirty;
        }

        private void OnDisable()
        {
            UserPrefs.MaxAnimatedCharacters.OnDirty -= OnSettingsDirty;
            UserPrefs.MaxVisibleCharacters.OnDirty -= OnSettingsDirty;
            UserPrefs.SimplifyExcessCharacters.OnDirty -= OnSettingsDirty;
        }

        private void OnSettingsDirty()
        {
            _settingsAreDirty = true;
            if (UserPrefs.SimplifyExcessCharacters)
            {
                _simplifyOffAndAllPlayersVisible = false;
            }
        }

        private void Update()
        {
            if (_simplifyOffAndAllPlayersVisible) return;

            CurrentTimeUpdate -= Time.deltaTime;
            if (CurrentTimeUpdate < 0)
            {
                CurrentTimeUpdate = UpdateInterval;
                SimplifyPlayers();
                SimplifyPets();
            }
            else
            {
                CurrentTimeDirtySettings -= Time.deltaTime;
                if (CurrentTimeDirtySettings < 0)
                {
                    CurrentTimeDirtySettings = DirtySettingsInterval;
                    if (_settingsAreDirty)
                    {
                        _settingsAreDirty = false;
                        SimplifyPlayers();
                        SimplifyPets();
                    }
                }
            }
        }

        private void SimplifyPlayers()
        {
            var localPlayer = Player.Local;
            if (localPlayer == null) return;
            var playerEntityId = Player.LocalEntityId;
            var doSimplify = UserPrefs.SimplifyExcessCharacters.Value;
            var maxAnimatedCharacters = MaxAnimatedCharactersOverride >= 0 ? MaxAnimatedCharactersOverride : UserPrefs.MaxAnimatedCharacters.Value;
            var maxVisibleCharacters = UserPrefs.MaxVisibleCharacters.Value;

            // var playerCount = MainSceneController.Shared.VisibleEntityManager.Players.Count - 1;
            // Debug.Log($"Simplifying {(doSimplify ? Mathf.Max(0, playerCount - maxAnimatedCharacters)  : 0)} of {playerCount} players");
            var visibleCount = 0;
            foreach (var playerInfo in MainSceneController.Shared.VisibleEntityManager.Players.OrderBy(a =>
                         Vector3.Distance(localPlayer.transform.position, a.Value.transform.position)))
            {
                //don't simplify local player
                if (playerInfo.Key == playerEntityId) continue;

                visibleCount++;
                TogglePlayerSimplifications(playerInfo.Value, doSimplify &&
                                             visibleCount > maxAnimatedCharacters,
                                             visibleCount <= maxVisibleCharacters);
            }

            if (!doSimplify)
            {
                _simplifyOffAndAllPlayersVisible = true;
            }
        }

        private void SimplifyPets()
        {
            var localPlayer = Player.Local;
            if (localPlayer == null) return;
            var playerEntityId = Player.LocalEntityId;
            var maxVisiblePets = UserPrefs.MaxVisiblePets.Value;

            var visibleCount = 0;
            foreach (var pet in PetEntity.AllPets.OrderBy(a =>
                         Vector3.Distance(localPlayer.transform.position, a.Value.transform.position)))
            {
                if (pet.Key == playerEntityId) continue; //Don't remove local player's pet

                visibleCount++;
                TogglePetSimplifications(pet.Value, visibleCount <= maxVisiblePets);
            }
        }

        private void TogglePlayerSimplifications(Player player, bool simplify, bool visible)
        {
            bool enableAnimators = visible & (!DisableAnimators | !simplify);
            foreach (var rend in player.GetRenderers())
            {
                //rend.receiveShadows = enableAnimators; //note: material overrides this
                rend.shadowCastingMode = enableAnimators ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }

            player.ToggleAnimator(enableAnimators);
            player.ToggleRenderers(visible);
        }

        private void TogglePetSimplifications(PetEntity pet, bool visible)
        {
            pet.ToggleRenderers(visible);
        }
    }
}