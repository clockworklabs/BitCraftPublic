using System;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using BitCraft.VFX;
using UnityEngine;
using UnityEngine.VFX;
using Random = UnityEngine.Random;

namespace BitCraft
{
    public class CrownEffects : MonoBehaviour
    {
        [SerializeField]
        private bool standaloneMode;

        [SerializeField]
        private VfxReference crownShineVfx;

        [SerializeField]
        private float positionalFollowSharpness = 20.0f;

        [SerializeField]
        private float rotationalFollowSharpness = 8.0f;

        [SerializeField]
        private float sinWaveAmplitude = 1.0f;

        [SerializeField]
        private float sinWaveFrequency = 0.2f;

        [SerializeField]
        private float horizontalNoiseAmplitude = 0.3f;

        [SerializeField]
        private float horizontalNoiseFrequency = 1.0f;

        [SerializeField]
        private float tiltStrength = 1.0f;

        [SerializeField]
        private float tiltClamp = 30.0f;

        [SerializeField]
        private float tiltSharpness = 1.0f;

        [SerializeField]
        private Collectible brokenCrown;

        private IEntity _owningEntity;
        private Vector3 _localPosAnchor;
        private Quaternion _localRotAnchor;
        private Transform _originalParent;
        private MeshFilter _crownMesh;
        private int? _activeCrownId;
        private VfxInstance _vfx;
        private Vector3 _smoothedAnchor;
        private Vector3 _smoothedAnchorVelocity;
        private Quaternion _flatRotationAnchor;
        private Quaternion _currentTilt;
        private bool _initialized;
        private bool _isBrokenCrown;

        private void Awake()
        {
            _owningEntity = GetComponentInParent<IEntity>();
            _localPosAnchor = transform.localPosition;
            _localRotAnchor = transform.localRotation;
            _originalParent = transform.parent;
            _crownMesh = GetComponent<MeshFilter>();
            if (_crownMesh == null)
            {
                enabled = false;
                return;
            }

            if (!standaloneMode)
            {
                // OnEnable detaches this object before the player's startup renderer hide.
                // Hide the imported placeholder until customization assigns the equipped mesh
                // and materials, including when appearance data is not available yet.
                _crownMesh.sharedMesh = null;
            }

            SetActiveCrown(null);
        }

        private void OnEnable()
        {
            transform.SetParent(null);
            SpacetimeService.conn.Db.VaultState.OnUpdate += VaultStateOnOnUpdate;
            FloatingOriginManager.OriginShifted += FloatingOriginManager_OnOriginShifted;
            GameInitializer.OnLoadingScreenEnd += ResetTransform;
        }

        private void OnDisable()
        {
            SpacetimeService.conn.Db.VaultState.OnUpdate -= VaultStateOnOnUpdate;
            FloatingOriginManager.OriginShifted -= FloatingOriginManager_OnOriginShifted;
            GameInitializer.OnLoadingScreenEnd -= ResetTransform;
        }

        private void Update()
        {
            if (_originalParent == null)
            {
                Destroy(gameObject);
                return;
            }

            if (standaloneMode)
            {
                _activeCrownId = 0;
                _initialized = true;
            }

            // There's a frame or two where the player is at the origin, wait for a bit.
            if (!_initialized && _owningEntity.EntityId > 0 && _originalParent.position != Vector3.zero)
            {
                CheckActive(VaultState.Get(_owningEntity.EntityId));
                _initialized = true;
            }

            if (_activeCrownId == null || !_initialized)
            {
                return;
            }

            var oldVel = _smoothedAnchorVelocity;

            // Positional Follow
            var targetPos = _originalParent.TransformPoint(_localPosAnchor);
            _smoothedAnchor = Vector3.SmoothDamp(_smoothedAnchor, targetPos, ref _smoothedAnchorVelocity,
                1.0f / positionalFollowSharpness);
            var verticalNoise = Mathf.Sin(Time.time * sinWaveFrequency) * sinWaveAmplitude;
            var horizontalNoise = new Vector2(Mathf.PerlinNoise1D(Time.time * horizontalNoiseFrequency) - 0.5f,
                Mathf.PerlinNoise1D(10000 + Time.time * horizontalNoiseFrequency) - 0.5f) * (2 * horizontalNoiseAmplitude);
            var noise = new Vector3(horizontalNoise.x, verticalNoise, horizontalNoise.y);
            var pos = _smoothedAnchor + noise;

            // Tilt calculation
            var acceleration = (_smoothedAnchorVelocity - oldVel) / Time.deltaTime;
            var accMag = acceleration.magnitude;
            var accDir = acceleration / accMag;
            var tiltRotateAxis = Vector3.Cross(accDir, Vector3.up);
            var tiltTargetDegrees = Mathf.Clamp(accMag * tiltStrength, -tiltClamp, tiltClamp);
            var tiltTarget = Quaternion.AngleAxis(tiltTargetDegrees, tiltRotateAxis);
            var tTilt = 1.0f - Mathf.Exp(-tiltSharpness * Time.deltaTime);
            _currentTilt = Quaternion.Slerp(_currentTilt, tiltTarget, tTilt);

            // Rotational follow + tilt addition
            var tRot = 1.0f - Mathf.Exp(-rotationalFollowSharpness * Time.deltaTime);
            var targetRot = _originalParent.rotation * _localRotAnchor;
            _flatRotationAnchor = Quaternion.Slerp(_flatRotationAnchor, targetRot, tRot);
            var rot = _currentTilt * _flatRotationAnchor;

            transform.position = pos;
            transform.rotation = rot;
        }

        private void VaultStateOnOnUpdate(EventContext dbEvent, VaultState oldvalue, VaultState newvalue)
        {
            if (_originalParent == null)
            {
                return;
            }

            if (_owningEntity.EntityId <= 0 || newvalue.EntityId != _owningEntity.EntityId)
            {
                return;
            }
            CheckActive(newvalue);
        }

        private void CheckActive(VaultState vaultState)
        {
            if (_originalParent == null)
            {
                return;
            }

            //Update() passes VaultState.Get(...) straight in, which is null for an entity that has no
            //vault row (or none subscribed yet).
            if (vaultState == null)
            {
                return;
            }

            //CollectibleDesc.Get returns null for an id the client has no descriptor for (a collectible
            //added server-side, or descs not subscribed yet), which threw inside the predicate.
            var activeCrownDesc = vaultState.Collectibles.FirstOrDefault(c => c.Activated &&
                                                                  CollectibleDesc.Get(c.Id)?.CollectibleType ==
                                                                  CollectibleType.Crown);

            var crownId = _originalParent.gameObject.activeInHierarchy ? activeCrownDesc?.Id : null;
            _isBrokenCrown = crownId != null && activeCrownDesc.Id == brokenCrown.id;

            if (crownId != _activeCrownId)
            {
                SetActiveCrown(crownId);
            }
        }

        private void SetActiveCrown(int? id)
        {
            Deactivate();
            _activeCrownId = id;
            if (id == null)
            {
                return;
            }

            ResetTransform();

            if (!_isBrokenCrown)
            {
                _vfx = Vfx.CreateInstance(crownShineVfx, gameObject);
                _vfx.transform.position = transform.position;
                _vfx.Follow(transform, false);
            }
        }

        private void Deactivate()
        {
            if (_vfx != null)
            {
                _vfx.ReleaseImmediate();
            }
            _activeCrownId = null;
        }

        private void FloatingOriginManager_OnOriginShifted(Vector3 offsetDelta)
        {
            transform.position += offsetDelta;
            _smoothedAnchor += offsetDelta;
        }

        private void ResetTransform()
        {
            if (_originalParent == null)
            {
                return;
            }

            transform.position = _originalParent.TransformPoint(_localPosAnchor);
            transform.rotation = _originalParent.rotation * _localRotAnchor;
            _smoothedAnchor = transform.position;
            _smoothedAnchorVelocity = Vector3.zero;
            _flatRotationAnchor = Quaternion.Euler(0, transform.rotation.y, 0);
            _currentTilt = Quaternion.identity;
        }

        public void SetVisible(bool isVisible)
        {
            GetComponent<MeshRenderer>().enabled = isVisible;
            if (_vfx != null)
            {
                _vfx.gameObject.GetComponent<VisualEffect>().enabled = isVisible;
            }
        }
    }
}
