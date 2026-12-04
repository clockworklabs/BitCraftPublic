using System;
using System.Collections;
using System.Collections.Generic;
using BitCraft.Audio;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.VFX
{
    public class VfxBench_AnimLayerBlendTest : MonoBehaviour
    {
        public Animator animator;
        public CombatAction combatAction;
        public float loopTime = 3.0f;
        public bool forcedMode;
        [ShowIf(nameof(forcedMode))]
        public string forcePlayStateName;
        public GameObject target;
        public Transform rangedAttackOriginOverride;
        private IEntity _entity;
        private IBuffAttachmentPoints _buffAttachmentPoints;
        private IBuffAttachmentPoints _targetAttachmentPoints;

        private Transform _rangedAttackOrigin;

        private void Awake()
        {
            _entity = GetComponentInParent<IEntity>();
            _buffAttachmentPoints = GetComponentInChildren<IBuffAttachmentPoints>();
            if (target != null)
            {
                _targetAttachmentPoints = target.GetComponentInChildren<IBuffAttachmentPoints>();
            }

        }

        private void OnEnable()
        {
            Stop();
            StartCoroutine(AnimLoop());

            _rangedAttackOrigin = transform;
            var charTransforms = GetComponentInChildren<CharacterTransforms>();

            if (rangedAttackOriginOverride != null)
            {
                _rangedAttackOrigin = rangedAttackOriginOverride;
            }
            else if (charTransforms)
            {
                _rangedAttackOrigin = charTransforms.RangedAttackOrigin;
            }
        }

        private void Update()
        {
            if (forcedMode)
            {
                return;
            }

            if (animator.GetBool("IsMoving"))
            {
                animator.SetLayerWeight(1, 1.0f);
            }
            else if (animator.GetCurrentAnimatorStateInfo(1).IsName("None") && !animator.IsInTransition(1))
            {
                animator.SetLayerWeight(1, 0.0f);
            }
        }

        private IEnumerator AnimLoop()
        {
            while (true)
            {
                PlayAnim();

                VfxEvents.RaiseCombatActionEvent(_entity?.EntityId ?? 0, combatAction.id, VfxEvents.ActionPhase.LeadUp);
                var leadIn = combatAction.leadInTime;
                yield return new WaitForSeconds(leadIn);

                VfxEvents.RaiseCombatActionEvent(_entity?.EntityId ?? 0, combatAction.id, VfxEvents.ActionPhase.Launch);
                if (combatAction.impactVfx.IsValid)
                {
                    StartCoroutine(Attack());
                }

                yield return new WaitForSeconds(loopTime - leadIn);
            }
        }

        private IEnumerator Attack()
        {
            SpawnBuffs(_buffAttachmentPoints, combatAction.selfBuffEffects);
            var targetTransform = _targetAttachmentPoints.GetAttachmentPoints(VfxAttachmentPoint.Chest)[0];

            if (combatAction.projectileSpeed <= 0)
            {
                SpawnBuffs(_targetAttachmentPoints, combatAction.targetBuffEffects);
                Vfx.PlayOneShot(combatAction.impactVfx, targetTransform.position, gameObject);
                EventAudio.CombatActionAudio.OnCombatActionVfx(targetTransform.position, combatAction.id);
                yield break;
            }

            var dist = Vector3.Distance(_rangedAttackOrigin.position, targetTransform.position) / HexMetrics.OuterRadius;
            var projectileTime = dist / combatAction.projectileSpeed;
            AttackProjectile.SpawnAndFire(combatAction.projectileVfx, _rangedAttackOrigin, targetTransform, projectileTime);

            yield return new WaitForSeconds(projectileTime);
            SpawnBuffs(_targetAttachmentPoints, combatAction.targetBuffEffects);
            Vfx.PlayOneShot(combatAction.impactVfx, targetTransform.position, gameObject);
            EventAudio.CombatActionAudio.OnCombatActionVfx(targetTransform.position, combatAction.id);
        }

        private void PlayAnim()
        {
            if (forcedMode)
            {
                animator.CrossFade(forcePlayStateName, 0.1f);
            }
            else
            {
                animator.SetInteger("UpperActionID", 1003);
                animator.SetInteger("AttackAnimID", combatAction.attackAnimation.GetPlayerAnimID());
                animator.SetTrigger("AttackStartTrigger");
            }
        }

        private void SpawnBuffs(IBuffAttachmentPoints attachmentPoints, List<Buff.BuffEffect> buffs)
        {
            if (buffs == null || buffs.Count == 0)
            {
                return;
            }

            var vfxInstances = new List<VfxInstance>();
            foreach (var buff in buffs)
            {
                if (!buff.buff.vfx.IsValid)
                {
                    continue;
                }

                var attachments = GetAttachmentPoints(attachmentPoints, buff.buff.vfxAttachmentPoint);
                foreach (var attachmentPoint in attachments)
                {
                    var inst = Vfx.CreateInstance(buff.buff.vfx, gameObject);
                    inst.transform.position = attachmentPoint.position;
                    inst.Follow(attachmentPoint, true);
                    inst.Play();
                    vfxInstances.Add(inst);
                }
            }

            StartCoroutine(BuffRemoveRoutine(vfxInstances));
        }

        private Transform[] GetAttachmentPoints(IBuffAttachmentPoints attachmentPoints, VfxAttachmentPoint point)
        {
            if (attachmentPoints == null)
            {
                return new[] { transform };
            }
            return attachmentPoints.GetAttachmentPoints(point);
        }

        private IEnumerator BuffRemoveRoutine(List<VfxInstance> instances)
        {
            yield return new WaitForSeconds(3.0f);
            foreach (var i in instances)
            {
                i.StopAndRelease();
            }
        }

        [Button, HorizontalGroup("MoveButtons")]
        private void Stop()
        {
            animator.SetBool("IsMoving", false);
        }

        [Button, HorizontalGroup("MoveButtons")]
        private void Walk()
        {
            animator.SetBool("IsMoving", true);
            animator.SetBool("IsRunning", false);
        }

        [Button, HorizontalGroup("MoveButtons")]
        private void Run()
        {
            animator.SetBool("IsMoving", true);
            animator.SetBool("IsRunning", true);
        }

        [Button]
        private void TakeHit()
        {
            animator.SetTrigger("Hit");
        }
    }
}