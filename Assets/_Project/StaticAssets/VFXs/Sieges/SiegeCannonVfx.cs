using System;
using System.Collections;
using System.Collections.Generic;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using BitCraft.VFX;
using lisandroct.Core.Utils;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft
{
    public class SiegeCannonVfx : MonoBehaviour
    {
        [SerializeField]
        private Animator animator;

        [SerializeField]
        private Transform barrelEnd;

        [SerializeField]
        private Transform barrelPivot;

        [SerializeField]
        private Transform cannonBasePivot;

        [SerializeField]
        private Transform cannonDeployableRoot;

        [SerializeField]
        private VfxReference projectileVfx;

        [SerializeField]
        private VfxReference projectileLaunchVfx;

        [SerializeField]
        private VfxReference projectileExplosionVfx;

        [SerializeField]
        private float chargeUpTime = 1.333f;

        [SerializeField]
        private float launchDelay = 0.1f;

        [SerializeField]
        private float projectileSpeed;

        [SerializeField]
        private float projectileArc = 0.2f;

        [SerializeField, Unit(Units.Second)]
        private float earlierAudioTiming = 0.2f;

        public static event Action<Vector3> OnShootStartAudio;
        public static event Action<Vector3> OnProjectileCollidedWithShieldAudio;
        public static event Action<Vector3> OnProjectileCollidedWithTowerAudio;

        private Vector3 FirePos => barrelEnd.position;
        private ulong EntityId => _entity?.EntityId ?? 0;

        private static int _chargeUpAnimId = Animator.StringToHash("ChargeUp");
        private static int _fireAnimId = Animator.StringToHash("Fire");

        private IEntity _entity;
        private ShieldVfx _targetShield;
        private Vector3 _flatDir;
        private float _totalDistance;
        private float _timeToTarget;
        private float _timeToBarrier;
        private float _peakHeight;
        private float _timeFromFireToExplosionShieldUp;
        private float _timeFromFireToExplosionShieldDown;
        private bool _initialized;
        private float _previousBattleTime;
        private ulong _targetBuildingEntityId;
        private ulong _siegeEntityId;
        private long _siegeStartTimestamp;
        private long _nextBattleTimestamp;
        private long _lastFiredBattleTimestamp;
        private float _barrelRestElevation;
        private bool _raisedAudioEvents;

        [Button]
        public void DebugFireAt(ShieldVfx shield)
        {
            SetTarget(shield);
            Fire();
        }

        private void Awake()
        {
            _entity = GetComponentInParent<IEntity>();
            _barrelRestElevation = Mathf.Rad2Deg * Mathf.Asin(barrelEnd.forward.y);
            if (_entity == null)
            {
                Debug.LogError($"This siege cannon doesn't have an IEntity in its parents!");
            }
        }

        private void Update()
        {
            if (EntityId == 0)
            {
                return; // Usually happens to a blueprint.
            }

            var engineState = SpacetimeService.global.Db.EmpireSiegeEngineState.EntityId.Find(EntityId);
            var siege = engineState == null
                ? null
                : Global.EmpireNodeSiegeState.GetActiveAttackerSiege(engineState.BuildingEntityId);
            if (siege == null || !siege.Active || !siege.StartTimestamp.HasValue)
            {
                ResetBattleTiming();
                return;
            }

            if (!_initialized || _targetBuildingEntityId != engineState.BuildingEntityId || _targetShield == null)
            {
                Initialize(engineState.BuildingEntityId, out var success);
                if (!success)
                {
                    ResetBattleTiming();
                    return;
                }
                _initialized = true;
            }

            var startTimestamp = siege.StartTimestamp.Value.MicrosecondsSinceUnixEpoch;
            if (_siegeEntityId != siege.EntityId || _siegeStartTimestamp != startTimestamp)
            {
                _siegeEntityId = siege.EntityId;
                _siegeStartTimestamp = startTimestamp;
                _lastFiredBattleTimestamp = 0;
                ResetBattleTiming();
            }

            var now = ServerTime.CurrentTime;
            var nextBattleTimestamp = Global.EmpireNodeSiegeState.GetNextChargeTimestampMillis((ulong)startTimestamp, now);
            var nextBattle = (nextBattleTimestamp - now) / 1000.0f;
            if (_nextBattleTimestamp != nextBattleTimestamp)
            {
                // Seed the countdown without replaying a launch window missed while unloaded.
                _nextBattleTimestamp = nextBattleTimestamp;
                _previousBattleTime = nextBattle;
                return;
            }

            var timeToExplosion = _targetShield.ShieldActive
                ? _timeFromFireToExplosionShieldUp
                : _timeFromFireToExplosionShieldDown;

            if (_previousBattleTime > timeToExplosion && nextBattle <= timeToExplosion
                && _lastFiredBattleTimestamp != nextBattleTimestamp)
            {
                _lastFiredBattleTimestamp = nextBattleTimestamp;
                Fire();
            }
            _previousBattleTime = nextBattle;
        }

        private void OnDisable()
        {
            _initialized = false;
            ResetBattleTiming();
        }

        private void ResetBattleTiming()
        {
            _nextBattleTimestamp = 0;
            _previousBattleTime = 0;
        }

        private void Fire()
        {
            StartCoroutine(FireRoutine());
        }

        private void SetTarget(ShieldVfx target)
        {
            _targetShield = target;
            var targetPos = target.ShootTarget.position;
            var toTarget = targetPos - FirePos;

            _totalDistance = toTarget.magnitude;
            _flatDir = toTarget / _totalDistance;
            _timeToTarget = _totalDistance / projectileSpeed;
            _peakHeight = projectileArc * _totalDistance;
            _timeToBarrier = (toTarget.sX0Z().magnitude - target.ShieldRadius) / projectileSpeed;
            _timeFromFireToExplosionShieldDown = chargeUpTime + launchDelay + _timeToTarget + 0.1f; // Slight extra delay because we want to time it to the biggest energy point of the explosion vfx, and not the very start of the explosion
            _timeFromFireToExplosionShieldUp = chargeUpTime + launchDelay + _timeToBarrier + _targetShield.TimeToExplosion + 0.1f;

            var launchAngleElevation = Mathf.Rad2Deg * Mathf.Asin(GetLaunchDirection().y);
            var barrelDelta = _barrelRestElevation - launchAngleElevation;
            barrelPivot.transform.localRotation = Quaternion.AngleAxis(barrelDelta, Vector3.up);

            var yawDelta = Vector3.SignedAngle(cannonDeployableRoot.forward, toTarget.sX0Z(), Vector3.up);
            cannonBasePivot.localEulerAngles = new Vector3(-90, 0, yawDelta);
        }

        private IEnumerator FireRoutine()
        {
            _raisedAudioEvents = false;
            animator.SetTrigger(_chargeUpAnimId);
            OnShootStartAudio?.Invoke(FirePos);

            yield return new WaitForSeconds(chargeUpTime);

            Vfx.PlayOneShot(projectileLaunchVfx, barrelEnd);
            animator.SetTrigger(_fireAnimId);

            yield return new WaitForSeconds(launchDelay);

            var projectileInstance = Vfx.CreateInstance(projectileVfx, gameObject);
            var p = projectileInstance.GetComponent<SiegeProjectileVfx>();
            var t = p.transform;
            t.position = FirePos;
            t.rotation = barrelEnd.rotation;

            var elapsed = 0.0f;
            var totalTime = _targetShield.ShieldActive ? _timeToBarrier : _timeToTarget;
            while (elapsed < totalTime)
            {
                elapsed += Time.deltaTime;
                elapsed = Mathf.Clamp(elapsed, 0, totalTime);

                var newPos = EvaluateProjectilePosition(elapsed);

                t.forward = newPos - t.position;
                t.position = newPos;

                CheckToRaiseAudioEvents(totalTime - elapsed);

                yield return null;
            }

            t.position = EvaluateProjectilePosition(totalTime);

            var collisionPos = t.position;
            if (_targetShield.ShieldActive)
            {
                _targetShield.PlayShieldAnim(collisionPos);
                yield return new WaitForSeconds(_targetShield.TimeToExplosion);
            }
            else
            {
                Vfx.PlayOneShot(projectileExplosionVfx, collisionPos, gameObject);
            }

            p.SetHeadActive(false);

            yield return new WaitForSeconds(3.0f);

            projectileInstance.ReleaseImmediate();
            p.SetHeadActive(true);
        }

        private void Initialize(ulong buildingEntityId, out bool success)
        {
            var foundTarget =
                MainSceneController.Shared.VisibleEntityManager.Buildings.TryGetValue(buildingEntityId,
                    out var targetBuildingFeature);
            if (!foundTarget)
            {
                success = false;
                return;
            }

            var target = targetBuildingFeature.Model.GetComponentInChildren<ShieldVfx>();
            if (target == null)
            {
                success = false;
                return;
            }

            SetTarget(target);
            _targetBuildingEntityId = buildingEntityId;
            success = true;
        }

        private Vector3 EvaluateProjectilePosition(float timeElapsed)
        {
            // Draw a straight line from the fire point to the target point. We will send the projectile along that path
            // but add some y to it to make it arc. We simply define a parabola running from (0,0) to (0, 1), with the 
            // turning point at halfway. Multiplying this entire parabola by some constant gives us whatever arc we want.
            // Add the value of this parabola to the straight/flat line and we have our arcing projectile.

            var flatPos = FirePos + _flatDir * (projectileSpeed * timeElapsed);
            var x = timeElapsed / _timeToTarget;
            var arcY = 4 * _peakHeight * x * (1 - x);
            return flatPos + Vector3.up * arcY;
        }

        private Vector3 GetLaunchDirection()
        {
            var newPos = EvaluateProjectilePosition(0.001f); // Should've used derivatives, but ain't nobody got time fo dat.
            return (newPos - FirePos).normalized;
        }

        private void CheckToRaiseAudioEvents(float timeToImpact)
        {
            if (_raisedAudioEvents)
            {
                return;
            }

            if (timeToImpact > earlierAudioTiming)
            {
                return;
            }

            if (_targetShield.ShieldActive)
            {
                OnProjectileCollidedWithShieldAudio?.Invoke(_targetShield.ShootTarget.position);
            }
            else
            {
                OnProjectileCollidedWithTowerAudio?.Invoke(_targetShield.ShootTarget.position);
            }
            _raisedAudioEvents = true;
        }
    }
}