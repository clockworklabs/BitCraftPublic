using System.Linq;
using BitCraft.Spacetime;
using BitCraft.VFX;
using Sirenix.OdinInspector;
using SpacetimeDB;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BitCraft
{
    public class LevelUpEffectManager : MonoBehaviour
    {
        public delegate void LevelUpHandler(SkillDesc skill, int level, Player player);
        public static event LevelUpHandler OnLevelUpNearby;

        [SerializeField]
        private VfxReference levelUpVfx;

        private void Start()
        {
            SpacetimeService.OnConnect += OnConnect;
        }

        private void OnConnect(DbConnection connection, Identity identity, string arg3)
        {
            connection.Db.ExperienceState.OnUpdate += OnExperienceUpdate;
        }

        private void OnExperienceUpdate(EventContext dbEvent, ExperienceState oldValue, ExperienceState newValue)
        {
            var oldStacks = oldValue.ExperienceStacks;
            var newStacks = newValue.ExperienceStacks;

            for (int i = 0, n = oldStacks.Count; i < n; i++)
            {
                var oldExp = oldStacks[i];
                var newExp = newStacks[i];

                if (oldExp.Level < newExp.Level && SkillDesc.TryGet(oldExp.SkillId, out var skill))
                {
                    if (MainSceneController.Shared.VisibleEntityManager.Players.TryGetValue(oldValue.EntityId, out var player))
                    {
                        var spawnPoint = player.transform.position;
                        var transformList = player.CharacterTransforms;
                        if (transformList != null && transformList.Chest != null)
                        {
                            var chestPos = transformList.Chest.position;
                            spawnPoint.x = chestPos.x;
                            spawnPoint.z = chestPos.z;
                        }
                        OnLevelUpNearby?.Invoke(skill, newExp.Level, player);
                        PlayEffect(player.transform, spawnPoint, skill.IconAssetName, newExp.Level, oldValue.EntityId == Player.LocalEntityId);
                    }
                    return;
                }
            }
        }

#if UNITY_EDITOR
        [SerializeField]
        private Transform testTarget;

        [Button]
        private void TestEffect()
        {
            if (testTarget == null)
            {
                testTarget = Player.Local.transform;
            }

            if (SpacetimeService.conn.IsActive)
            {
                var randomIndex = Random.Range(0, SkillDesc.Enumerator.Count());
                var randomSkill = SkillDesc.Enumerator.ElementAt(randomIndex);
                PlayEffect(testTarget, testTarget.position, randomSkill.IconAssetName, Random.Range(0, 99), false);
            }
            else
            {
                var icons = new string[]
                {
                    "\uffea", "\uffe5", "\uffe4", "\uffed", "\uffef", "\uffee", "\uffec", "\uffeb", "\ufff0",
                    "\uffe7", "\uffe8", "\uffe6", "\uffe9"
                };
                var randomIcon = icons[Random.Range(0, icons.Length)];
                PlayEffect(testTarget, testTarget.position, randomIcon, Random.Range(0, 99), false);
            }
        }
#endif

        private void PlayEffect(Transform follow, Vector3 spawnPos, string skillIcon, int level, bool localPlayer)
        {
            var vfx = Vfx.PlayOneShot(levelUpVfx, spawnPos);
            var canvas = vfx.GetComponent<LevelupTextCanvas>();
            canvas.Setup(skillIcon, level, localPlayer);
            vfx.Follow(follow, true);
        }
    }
}