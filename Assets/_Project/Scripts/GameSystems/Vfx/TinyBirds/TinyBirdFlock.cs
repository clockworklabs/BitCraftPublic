using System;
using System.Collections;
using System.Collections.Generic;
using BitCraft.VFX;
using lisandroct.Core.Utils;
using Sirenix.OdinInspector;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;
using Random = UnityEngine.Random;

namespace BitCraft
{
    public class TinyBirdFlock : MonoBehaviour
    {
        private struct Bird
        {
            public VfxInstance Obj;
            public BezierCurve Curve;
            public float FlyAwayTime;
            public float PauseTime;
            public Coroutine FlyAwayCoroutine;
        }

        public event Action<TinyBirdFlock> OnSequenceDone;

        [SerializeField]
        private List<VfxReference> birdVfx;

        [SerializeField]
        private VfxReference featherVfx;

        [SerializeField, MinMaxSlider(1, 10)]
        private Vector2Int birdsInFlock;

        [SerializeField, Range(0, HexMetrics.TerrainInnerRadius)]
        private float spawnRadius = 7;

        [SerializeField]
        private float scatterAngle = 30;

        [SerializeField, MinMaxSlider(0, 1)]
        private Vector2 scatterPause;

        [SerializeField, MinMaxSlider(0.5f, 10.0f)]
        private Vector2 flyAwayTime;

        [SerializeField, MinMaxSlider(0, 300)]
        private Vector2 flyAwayDistance;

        [SerializeField, MinMaxSlider(0, 300)]
        private Vector2 flyAwayHeight;

        [SerializeField, MinMaxSlider(0.5f, 3.0f)]
        private Vector2 birdScale;

        [SerializeField]
        private float flightCurve;

        [SerializeField]
        private AnimationCurve speedCurve;

        [SerializeField]
        private AnimationCurve scaleCurve;

        private List<VfxInstance> _birds;
        private bool _onGround;
        public VfxInstance VfxInstance { get; private set; }

        private static readonly int TakeOffTriggerHash = Animator.StringToHash("TakeOff");
        private static readonly int Idle1Hash = Animator.StringToHash("Idle1");
        private static readonly int Idle2Hash = Animator.StringToHash("Idle2");
        private const float DefaultScale = 3.5f;

        public void Initialize()
        {
            if (VfxInstance == null)
            {
                VfxInstance = GetComponent<VfxInstance>();
            }

            var pos = transform.position;
            var count = Random.Range(birdsInFlock.x, birdsInFlock.y + 1);
            _birds = new List<VfxInstance>();
            for (var i = 0; i < count; i++)
            {
                var spawnOffset = Random.insideUnitCircle * spawnRadius;
                var spawnPoint = new Vector3(pos.x + spawnOffset.x, transform.position.y, pos.z + spawnOffset.y);
                var randomBird = birdVfx[Random.Range(0, birdVfx.Count)];
                var birdObj = Vfx.CreateInstance(randomBird, gameObject);
                birdObj.transform.position = spawnPoint;
                birdObj.transform.eulerAngles = new Vector3(0, Random.Range(0, 360), 0);
                birdObj.transform.localScale = DefaultScale * Random.Range(birdScale.x, birdScale.y) * Vector3.one;

                var idleState = Random.value > 0.5f ? Idle1Hash : Idle2Hash;
                var idleTime = Random.value;
                birdObj.GetComponent<Animator>().Play(idleState, 0, idleTime);

                _birds.Add(birdObj);
            }
        }

        public void ScatterBirds(Vector3 direction)
        {
            if (_onGround)
            {
                _onGround = false;
                StartCoroutine(TakeOffSequence(direction));
            }
        }

        private void OnEnable()
        {
            _onGround = true;
        }

        private void OnDisable()
        {
            if (_birds != null)
            {
                foreach (var bird in _birds)
                {
                    bird.ReleaseImmediate();
                }
            }
            _birds = null;
        }

        private void OnTriggerEnter(Collider other)
        {
            var direction = (transform.position - other.transform.position).sX0Z().normalized;
            ScatterBirds(direction);
        }

        private IEnumerator TakeOffSequence(Vector3 direction)
        {
            var movingBirds = new List<Bird>();

            foreach (var bird in _birds)
            {
                var randomDegrees = Random.Range(-scatterAngle, scatterAngle) / 2.0f;
                var randomRotation = Quaternion.Euler(0, randomDegrees, 0) * Quaternion.LookRotation(direction);
                var randomDir = randomRotation * Vector3.forward;
                var endpoint = randomDir * Random.Range(flyAwayDistance.x, flyAwayDistance.y) +
                                      Vector3.up * Random.Range(flyAwayHeight.x, flyAwayHeight.y);

                var knot1 = new BezierKnot(Vector3.zero, float3.zero, randomDir * flightCurve);
                var knot2 = new BezierKnot(endpoint, Vector3.up, float3.zero);
                BezierCurve curve = new BezierCurve(knot1, knot2);
                var flyTime = Random.Range(flyAwayTime.x, flyAwayTime.y);
                var pauseTime = Random.Range(scatterPause.x, scatterPause.y);
                var movingBird = new Bird() { Curve = curve, Obj = bird, FlyAwayTime = flyTime, PauseTime = pauseTime };
                movingBird.FlyAwayCoroutine = StartCoroutine(TakeOffForBird(movingBird, direction));

                movingBirds.Add(movingBird);
            }

            foreach (var movingBird in movingBirds)
            {
                yield return movingBird.FlyAwayCoroutine;
            }

            OnSequenceDone?.Invoke(this);
        }

        private IEnumerator TakeOffForBird(Bird bird, Vector3 direction)
        {
            var birdTransform = bird.Obj.transform;
            var originalScale = birdTransform.localScale;
            var originalLocalPos = birdTransform.localPosition;

            yield return new WaitForSeconds(bird.PauseTime);

            Vfx.PlayOneShot(featherVfx, birdTransform.position, Quaternion.LookRotation(direction), Vector3.one, gameObject);
            bird.Obj.GetComponent<Animator>().SetTrigger(TakeOffTriggerHash);

            float elapsed = 0;
            while (elapsed <= bird.FlyAwayTime)
            {
                var progress = speedCurve.Evaluate(elapsed / bird.FlyAwayTime);
                birdTransform.localPosition = (Vector3)CurveUtility.EvaluatePosition(bird.Curve, progress) + originalLocalPos;
                birdTransform.forward = CurveUtility.EvaluateTangent(bird.Curve, progress);
                birdTransform.localScale = originalScale * scaleCurve.Evaluate(progress);

                yield return null;

                elapsed += Time.deltaTime;
            }
        }
    }
}