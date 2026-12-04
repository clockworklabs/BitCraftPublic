using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft._Project.StaticAssets.InProgress.Tree_package;
using BitCraft.Spacetime;
using BitCraft.IconsTool;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;
using UnityEngine.Serialization;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace BitCraft.VFX.Emitters
{
    public class OnTreeDepleted : VFXSourceBehaviour
    {
        [Serializable]
        private class Branch
        {
            [OnValueChanged(nameof(OnGameObjectChange))]
            public GameObject GameObject;

            public Vector3 LocalCenter;
            public Rigidbody Rigidbody { get; set; }
            private Transform _originalParent;

            public void DetachFromParent()
            {
                _originalParent = GameObject.transform.parent;
                GameObject.transform.SetParent(null);
            }

            public void ReattachToOriginalParent()
            {
                GameObject.transform.SetParent(_originalParent);
                GameObject.transform.localPosition = Vector3.zero;
                GameObject.transform.localRotation = Quaternion.identity;
            }

            public void CalculateLocalCenter()
            {
                Vector3 center = Vector3.zero;
                if (GameObject)
                {
                    var coll = GameObject.GetComponentInChildren<CapsuleCollider>();
                    if (coll)
                    {
                        var centerWorldSpace = coll.transform.TransformPoint(coll.center);
                        center = GameObject.transform.InverseTransformPoint(centerWorldSpace);
                    }
                }

                LocalCenter = center;
            }

            private void OnGameObjectChange()
            {
                CalculateLocalCenter();
            }

            public void DrawGizmos()
            {
                if (!GameObject)
                    return;

                Gizmos.color = Color.green;
                Gizmos.DrawSphere(GameObject.transform.TransformPoint(LocalCenter), 0.5f);
            }
        }

        [FoldoutGroup("Setup Physics", expanded: false), SerializeField]
        private Transform trunkRoot;

        [FoldoutGroup("Setup Physics"), SerializeField]
        private Transform stumpRoot;

        [FoldoutGroup("Setup Physics"), SerializeField]
        private float stumpTrunkSeparator = 2.0f;

        [FoldoutGroup("Setup Physics"), SerializeField]
        private float treeHeight = 35.0f;

        [FoldoutGroup("Setup Physics"), SerializeField]
        private float colliderRadius = 2.0f;

        // Added only while the trunk falls. A kinematic body on a standing tree turns every collider under the trunk,
        // including the large FadeDitherOpaque triggers, into a kinematic shape, and the broadphase then re-tests the
        // camera's OcclusionCollider against all of them every physics step.
        private Rigidbody trunkBody;

        [SerializeField]
        private Vector3 forceApplyPosition;

        [SerializeField]
        private float fallSpeedMultiplier = 2;

        [SerializeField, BoxGroup("Fall Start")]
        private VfxInstanceList fallStartVfx;

        [SerializeField, BoxGroup("Fall Impact")]
        private VfxInstanceList fallImpactVfx;

        [SerializeField, BoxGroup("Fall Impact")]
        [InlineButton("AutoDetectBranches", SdfIconType.Search, "Detect", ShowIf = nameof(breakOffBranches))]
        private bool breakOffBranches;

        [SerializeField, BoxGroup("Fall Impact"), ShowIf(nameof(breakOffBranches)), TableList]
        private List<Branch> branchesToBreak = new();

        private FeatureEntity _featureEntity;
        private List<FadeDitherOpaque> _fallVisibilityParts;
        private bool _isFalling;
        private bool _branchesDetached;
        private bool _hasCollided;
        private SubscriptionDictionary<VfxEvents.ExtractDepletionKey, VfxEvents.ExtractDepletionArgs>.SubscriptionToken _token;

        private const int FallingTreePhysicsLayer = 26;
        private const int GroundPhysicsLayer = 25;
        private const float TreePushForce = 0.5f;
        private const float ForceDespawnTimeout = 8.0f;
        private const int TerrainColliderRadius = 4;

#if UNITY_EDITOR
        private const string TreePhysicsMatPath =
            "Assets/_Project/StaticAssets/PhysicsMaterials/FallingTree.physicMaterial";
#endif

        public static event Action<Vector3> OnTreeCut;
        public static event Action<Vector3> OnTreeImpactGround;

        public override void Initialize(VFXSource source)
        {
            base.Initialize(source);
            _featureEntity = source.GetComponentInParent<FeatureEntity>();
            if (_featureEntity)
                _featureEntity.KeepAliveDuringDeplete = true;
        }

        private void EnsureTrunkBody()
        {
            if (!trunkBody)
                trunkBody = trunkRoot.gameObject.GetOrAddComponent<Rigidbody>();
        }

        public override void OnEnable()
        {
            _token = VfxEvents.OnExtractDepleted.Subscribe(
                new VfxEvents.ExtractDepletionKey() { ExtractEntityId = EntityId }, OnDepleted);
        }

        public override void OnDisable()
        {
            VfxEvents.OnExtractDepleted.Unsubscribe(_token);
            ClearLocalFallVisibility();
        }

        public override string GetDescription()
        {
            return
                "When this tree becomes depleted, then this tree will get felled. Its trunk will detach from the stump, " +
                "and the trunk will fall using physics. Vfx can play as it start falling, and when it collides.";
        }

        public override bool ListenForFixedUpdates => true;

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (_isFalling)
            {
                var force = Physics.gravity * (fallSpeedMultiplier - 1);
                trunkBody.AddForce(force);

                if (_branchesDetached)
                {
                    foreach (var branch in branchesToBreak)
                        branch.Rigidbody.AddForce(force);
                }
            }
        }

        private void OnDepleted(VfxEvents.ExtractDepletionArgs args)
        {
            var triggeringPlayer = args.Player;
            Vector3 fallDirection;

            if (!triggeringPlayer)
            {
                float angle = Random.Range(0, 2 * Mathf.PI);
                fallDirection = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            }
            else
            {
                fallDirection = Transform.position - triggeringPlayer.transform.position;
                fallDirection.y = 0;
                fallDirection.Normalize();
            }

            //force LOD to 0 so that tree animates correctly
            var lodGroup = _featureEntity.GetComponent<FadeDitherOpaqueLOD>();
            if (lodGroup != null)
            {
                lodGroup.LockLOD(0);
            }

            if ((args.PlayerEntityId != 0 && args.PlayerEntityId == Player.LocalEntityId) ||
                (_featureEntity.EntityId != 0 && _featureEntity.EntityId == TreeTopVisibility.ChoppingEntityId))
            {
                _fallVisibilityParts ??= new List<FadeDitherOpaque>();
                _featureEntity.GetComponentsInChildren(true, _fallVisibilityParts);
                foreach (var part in _fallVisibilityParts)
                {
                    part.SetFallVisibilityOverride(true);
                }
            }

            Fall(fallDirection);
        }

        private void ClearLocalFallVisibility()
        {
            if (_fallVisibilityParts == null)
            {
                return;
            }

            foreach (var part in _fallVisibilityParts)
            {
                if (part != null)
                {
                    part.SetFallVisibilityOverride(false);
                }
            }
            _fallVisibilityParts.Clear();
        }

        private void Fall(Vector3 fallDir)
        {
            OnTreeCut?.Invoke(trunkRoot.position);
            _isFalling = true;
            Vector3 forcePos = trunkRoot.TransformPoint(forceApplyPosition);

            EnsureTrunkBody();
            trunkBody.isKinematic = false;
            trunkBody.AddForceAtPosition(TreePushForce * fallDir, forcePos, ForceMode.VelocityChange);

            Play(fallStartVfx);

            var collisionDetector = trunkBody.gameObject.GetOrAddComponent<CollisionDetector>();
            collisionDetector.OnCollisionEnterEvent -= OnTrunkCollision;
            collisionDetector.OnCollisionEnterEvent += OnTrunkCollision;

            Source.StopAllCoroutines();
            Source.StartCoroutine(TreeFallTimeout());
        }

        private void OnTrunkCollision(Collision collision)
        {
            if (collision.gameObject.layer != GroundPhysicsLayer)
                return;

            if (!_hasCollided)
            {
                _hasCollided = true;
                Source.StartCoroutine(TreeDisappearSequence());
            }
        }

        private IEnumerator TreeFallTimeout()
        {
            yield return new WaitForSeconds(ForceDespawnTimeout);

            if (!_hasCollided)
            {
                _hasCollided = true;
                Source.StartCoroutine(TreeDisappearSequence());
            }
        }

        private IEnumerator TreeDisappearSequence()
        {
            OnTreeImpactGround?.Invoke(trunkBody.position);
            Play(fallImpactVfx);
            fallStartVfx.Stop();

            if (breakOffBranches)
                BreakBranches();

            yield return new WaitForSeconds(0.05f);

            trunkBody.gameObject.SetActive(false);
            stumpRoot.gameObject.SetActive(false);

            yield return new WaitForSeconds(4.0f);

            if (breakOffBranches)
                ResetBranches();

            _featureEntity.InvokeDepleteAnimationDone();
        }

        private void Play(VfxInstanceList vfx)
        {
            vfx.Play();
            if (!vfx.Following)
                vfx.UnparentAndFollowParent();
        }

        private void BreakBranches()
        {
            foreach (var branch in branchesToBreak)
            {
                if (branch.GameObject.transform.parent == null)
                    continue;

                branch.DetachFromParent();

                var rb = branch.GameObject.GetOrAddComponent<Rigidbody>();
                branch.Rigidbody = rb;
                rb.isKinematic = false;
                rb.centerOfMass = branch.LocalCenter;
                var forceDir = Vector3.Normalize(Vector3.up + Random.insideUnitSphere);
                float forceMagnitude = Random.Range(8, 12);
                float torqueMagnitude = Random.Range(0, .5f);

                rb.AddForce(forceMagnitude * forceDir, ForceMode.VelocityChange);
                rb.AddTorque(torqueMagnitude * Random.insideUnitSphere, ForceMode.VelocityChange);
            }

            _branchesDetached = true;
        }

        private void ResetBranches()
        {
            foreach (var branch in branchesToBreak)
            {
                if (branch.GameObject.transform.parent != null)
                    continue;

                var rb = branch.GameObject.GetComponent<Rigidbody>();
                if (rb)
                    rb.isKinematic = true;

                branch.ReattachToOriginalParent();
            }

            _branchesDetached = false;
        }

        #region Editor

        private Vector3 _startPosLocal;
        private Quaternion _startRotLocal;

        [Button(SdfIconType.Play), HorizontalGroup("Tests")]
        private void Test()
        {
            float angle = Random.Range(0, 2 * Mathf.PI);
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));

            var trunkTransform = trunkRoot;
            _startPosLocal = trunkTransform.localPosition;
            _startRotLocal = trunkTransform.localRotation;

            Fall(dir);
        }

        [Button(SdfIconType.ArrowClockwise), HorizontalGroup("Tests")]
        private void Reset()
        {
            _isFalling = false;
            ClearLocalFallVisibility();
            if (trunkBody)
            {
                if (Application.isPlaying)
                    Object.Destroy(trunkBody);
                else
                    Object.DestroyImmediate(trunkBody);
                trunkBody = null;
            }

            var trunkTransform = trunkRoot;
            trunkTransform.localPosition = _startPosLocal;
            trunkTransform.localRotation = _startRotLocal;

            trunkTransform.gameObject.SetActive(true);
            stumpRoot.gameObject.SetActive(true);

            if (breakOffBranches)
                ResetBranches();

            Source.StopAllCoroutines();
            _hasCollided = false;
        }

#if UNITY_EDITOR
        private bool TrunkActive => trunkRoot && trunkRoot.gameObject.activeSelf;
        private bool StumpActive => stumpRoot && stumpRoot.gameObject.activeSelf;

        [Button(Icon = SdfIconType.Eye), HorizontalGroup("Setup Physics/ShowHide"),
         ShowIf(nameof(TrunkActive))]
        private void HideTrunk()
        {
            trunkRoot.gameObject.SetActive(false);
        }

        [Button(Icon = SdfIconType.Eye), HorizontalGroup("Setup Physics/ShowHide"),
         HideIf(nameof(TrunkActive))]
        private void ShowTrunk()
        {
            trunkRoot.gameObject.SetActive(true);
        }

        [Button(Icon = SdfIconType.Eye), HorizontalGroup("Setup Physics/ShowHide"),
         ShowIf(nameof(StumpActive))]
        private void HideStump()
        {
            stumpRoot.gameObject.SetActive(false);
        }

        [Button(Icon = SdfIconType.Eye), HorizontalGroup("Setup Physics/ShowHide"),
         HideIf(nameof(StumpActive))]
        private void ShowStump()
        {
            stumpRoot.gameObject.SetActive(true);
        }

        [Button(Icon = SdfIconType.Wrench), FoldoutGroup("Setup Physics")]
        private void SetupPhysics()
        {
            // The trunk gets its Rigidbody at runtime when it falls (see EnsureTrunkBody).
            var bakedBody = trunkRoot.gameObject.GetComponent<Rigidbody>();
            if (bakedBody)
                Object.DestroyImmediate(bakedBody);

            SetupCapsuleCollider(trunkRoot, (stumpTrunkSeparator + treeHeight) / 2.0f, treeHeight - stumpTrunkSeparator,
                "TrunkFallCollider");
            SetupCapsuleCollider(stumpRoot, stumpTrunkSeparator / 2.0f, stumpTrunkSeparator,
                "StumpCollider");

            forceApplyPosition =
                trunkRoot.transform.InverseTransformPoint(trunkRoot.transform.position + Vector3.up * treeHeight);
        }

        private void SetupCapsuleCollider(Transform parent, float centerY, float height, string colliderName)
        {
            var existingColls = parent.GetComponentsInChildren<CapsuleCollider>();
            var existingColl = existingColls.FirstOrDefault(c => c.gameObject.layer == FallingTreePhysicsLayer);
            if (existingColl)
                Object.DestroyImmediate(existingColl.gameObject);

            GameObject colliderObj = new GameObject(colliderName);
            var coll = colliderObj.AddComponent<CapsuleCollider>();

            Vector3 collPos = trunkRoot.position;
            collPos.y = centerY;
            colliderObj.transform.position = collPos;

            coll.height = height;
            coll.radius = colliderRadius;

            colliderObj.transform.SetParent(parent);
            colliderObj.layer = FallingTreePhysicsLayer;

            coll.material = AssetDatabase.LoadAssetAtPath<PhysicMaterial>(TreePhysicsMatPath);
        }

        private void AutoDetectBranches()
        {
            if (!trunkRoot)
                return;

            var branchParent = trunkRoot.Find("Trunk Collider");
            if (!branchParent)
            {
                branchParent = trunkRoot.Find("TrunkCollider");
                if (!branchParent)
                    return;
            }

            for (int i = 0; i < branchParent.childCount; i++)
            {
                var branchObj = branchParent.GetChild(i).gameObject;
                bool exists = branchesToBreak.Any(b => b.GameObject == branchObj);
                if (exists)
                    continue;

                var branch = new Branch() { GameObject = branchObj };
                branch.CalculateLocalCenter();
                branchesToBreak.Add(branch);
            }
        }
#endif

        public override void OnDrawGizmosSelected()
        {
            if (!trunkRoot)
                return;

            if (breakOffBranches && branchesToBreak != null)
            {
                foreach (var branch in branchesToBreak)
                    branch.DrawGizmos();
            }

            Gizmos.color = Color.red;
            Gizmos.DrawSphere(trunkRoot.TransformPoint(forceApplyPosition), 1.0f);

            var trunkPos = trunkRoot.position;
            Vector3 bot = trunkPos + Vector3.up * colliderRadius;
            Vector3 top = trunkPos + Vector3.up * (treeHeight - colliderRadius);
            Vector3 separatorBottom = trunkPos + Vector3.up * (stumpTrunkSeparator - colliderRadius);
            Vector3 separatorTop = trunkPos + Vector3.up * (stumpTrunkSeparator + colliderRadius);

            Gizmos.color = new Color(0, 1.0f, 1.0f, 1.0f);
            Gizmos.DrawSphere(bot, colliderRadius);
            Gizmos.DrawSphere(separatorBottom, colliderRadius);

            Gizmos.color = new Color(1.0f, 1.0f, 0.0f, 1.0f);
            Gizmos.DrawSphere(separatorTop, colliderRadius);
            Gizmos.DrawSphere(top, colliderRadius);

            Gizmos.color = new Color(0.5f, 1.0f, 0, 0.5f);

            int sphereCount = 0;
            Vector3 topOfSphere = trunkPos + Vector3.up * colliderRadius * 2;
            while (topOfSphere.y <= treeHeight && sphereCount <= 100)
            {
                Vector3 center = topOfSphere - Vector3.up * colliderRadius;

                // Don't draw spheres that collide with the separators, looks cleaner this way.
                bool bigOverlap = Mathf.Abs(center.y - bot.y) <= colliderRadius ||
                                  Mathf.Abs(center.y - top.y) <= colliderRadius ||
                                  Mathf.Abs(center.y - separatorBottom.y) <= colliderRadius ||
                                  Mathf.Abs(center.y - separatorTop.y) <= colliderRadius;

                if (!bigOverlap)
                    Gizmos.DrawSphere(center, colliderRadius);

                topOfSphere += Vector3.up * colliderRadius;
                sphereCount++;
            }
        }

        #endregion
    }
}