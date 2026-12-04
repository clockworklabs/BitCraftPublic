using System;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;
using Token =
    BitCraft.VFX.SubscriptionDictionary<ulong, BitCraft.VFX.VfxEvents.CombatActionEventArgs>.SubscriptionToken;

namespace BitCraft.VFX.Emitters
{
    public class CombatActionVfx : VFXSourceBehaviour
    {
        private enum TelegraphType
        {
            RangeHex,
            Circle,
        }

        [SerializeField, Required]
        private CombatAction combatAction;

        [SerializeField]
        private bool spawnTelegraph;

        [SerializeField, InfoBox("To add entity radius to telegraph radius"), ShowIf(nameof(spawnTelegraph))]
        private Enemy enemy;

        [SerializeField, ShowIf(nameof(spawnTelegraph))]
        private TelegraphType telegraphType;

        [SerializeField, ShowIf(nameof(spawnTelegraph))]
        private VfxReference specializedTelegraph;

        [SerializeField]
        private VfxReference impactVfx;

        private Token _token;

        public override void OnEnable()
        {
            if (EntityId == 0)
            {
                return;
            }

            _token = VfxEvents.OnCombatAction.Subscribe(EntityId, OnCombatAction);
        }

        public override void OnDisable()
        {
            VfxEvents.OnCombatAction.Unsubscribe(_token);
        }

        public override string GetDescription()
        {
            return "Plays VFX when a CombatAction starts.";
        }

        private void OnCombatAction(VfxEvents.CombatActionEventArgs args)
        {
            if (args.combatActionId != combatAction.id)
            {
                return;
            }

            switch (args.phase)
            {
                case VfxEvents.ActionPhase.LeadUp:
                    DoLeadUpVfx();
                    break;
                case VfxEvents.ActionPhase.Launch:
                    DoLaunchVfx();
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private void DoLeadUpVfx()
        {
            if (!spawnTelegraph)
            {
                return;
            }

            var extraRadius = enemy != null ? enemy.radius : 0;
            switch (telegraphType)
            {
                case TelegraphType.RangeHex:
                    DamageTelegraphSpawner.Instance.SpawnHexForAttackRange(Transform.position,
                        combatAction.maxRange + extraRadius,
                        combatAction.leadInTime, EntityId, specializedTelegraph);
                    break;

                case TelegraphType.Circle:
                    var radius = HexMetrics.TerrainInnerRadius * (combatAction.maxRange + extraRadius);
                    DamageTelegraphSpawner.Instance.SpawnCircleTelegraph(Transform.position, radius,
                        combatAction.leadInTime, EntityId, specializedTelegraph);
                    break;
            }
        }

        private void DoLaunchVfx()
        {
            Vfx.PlayOneShot(impactVfx, Transform.position);
        }
    }
}