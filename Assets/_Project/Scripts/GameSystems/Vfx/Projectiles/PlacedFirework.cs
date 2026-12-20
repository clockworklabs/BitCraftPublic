using UnityEngine;

namespace BitCraft.VFX
{
    /// <summary>
    /// Firework visuals, used by two prefabs (see FireworkPlaceables):
    /// - The placeable model (Prefabs/Placeables/Firework): the rocket sits on its tile with the fuse sparking
    ///   (<see cref="launchAfterFuse"/> off) until the server's growth timer removes the placeable.
    /// - The FireworkLaunch vfx, played where that placeable was removed (<see cref="fuseSeconds"/> 0):
    ///   the rocket climbs with a trail, disappears, and a coloured shell bursts at the top.
    /// As a pooled vfx it reports alive until the last particle dies, so <see cref="VfxInstance.ReleaseWhenDone"/>
    /// returns it to the pool then. The particle systems are built in code on the first Update, after VfxInstance has
    /// collected its own particles in Awake, so VfxInstance never plays or waits on them; tune the look with the fields below.
    /// </summary>
    public class PlacedFirework : MonoBehaviour, IVfxAliveIndicator
    {
        private enum Phase
        {
            Fuse,
            Launch,
            Burst,
            Done,
        }

        [Header("Parts")]
        [Tooltip("The rocket model. It sits on the ground during the fuse, then flies up and is hidden at the burst.")]
        [SerializeField] private Transform rocket;
        [Tooltip("Height of the fuse tip above the rocket's pivot.")]
        [SerializeField] private float fuseTipHeight = 0.8f;
        [Tooltip("Additive particle material used by every spark.")]
        [SerializeField] private Material sparkMaterial;

        [Header("Timing")]
        [Tooltip("Seconds the fuse burns before launch. 0 launches straight away with no fuse.")]
        [SerializeField] private float fuseSeconds = 2.2f;
        [Tooltip("Off for the placeable model: the fuse burns until the placeable is removed, and FireworkLaunch takes over.")]
        [SerializeField] private bool launchAfterFuse = true;
        [SerializeField] private float riseSeconds = 1.0f;
        [SerializeField] private Vector2 burstHeight = new(12f, 15f);

        [Header("Burst")]
        [SerializeField] private int burstCount = 140;
        [SerializeField] private Vector2 burstSpeed = new(6.5f, 9f);
        [SerializeField] private Vector2 burstLifetime = new(1.2f, 1.8f);
        [SerializeField] private int glitterCount = 60;
        [Tooltip("Multiplies the size of every spark, trail, burst and flash particle.")]
        [SerializeField] private float particleSize = 1f;
        [Tooltip("Each burst picks two of these at random.")]
        [SerializeField] private Color[] burstColors =
        {
            new(1f, 0.25f, 0.2f),
            new(1f, 0.8f, 0.2f),
            new(0.3f, 1f, 0.4f),
            new(0.3f, 0.6f, 1f),
            new(0.85f, 0.35f, 1f),
            new(1f, 1f, 1f),
        };

        private static readonly Color FuseColor = new(1f, 0.75f, 0.3f);
        private static readonly Color TrailColor = new(1f, 0.6f, 0.25f);

        private Renderer[] _rocketRenderers = new Renderer[0];
        private ParticleSystem _fuse;
        private ParticleSystem _trail;
        private ParticleSystem _burst;
        private ParticleSystem _glitter;
        private ParticleSystem _flash;
        private Vector3 _rocketRest;
        private Quaternion _rocketRestRotation;
        private Phase _phase = Phase.Done;
        private bool _built;
        private bool _restartPending;
        private float _phaseTime;
        private float _apex;
        private Vector2 _wobble;

        public bool IsAlive => _phase != Phase.Done;

        private void Build()
        {
            _built = true;
            if (rocket != null)
            {
                _rocketRest = rocket.localPosition;
                _rocketRestRotation = rocket.localRotation;
                // Before the particle systems are added, so only the model's own renderers are toggled.
                _rocketRenderers = rocket.GetComponentsInChildren<Renderer>(true);
            }

            var fuseParent = rocket != null ? rocket : transform;
            _fuse = CreateSystem("Fuse", fuseParent, Vector3.up * fuseTipHeight, ConfigureFuse);
            _trail = CreateSystem("Trail", fuseParent, Vector3.zero, ConfigureTrail);
            _burst = CreateSystem("Burst", transform, Vector3.zero, ConfigureBurst);
            _glitter = CreateSystem("Glitter", _burst.transform, Vector3.zero, ConfigureGlitter);
            _flash = CreateSystem("Flash", _burst.transform, Vector3.zero, ConfigureFlash);
        }

        private void OnEnable()
        {
            // Alive from the moment it is taken from the pool; the timeline itself starts on the next Update.
            _phase = Phase.Fuse;
            _restartPending = true;
        }

        private void Restart()
        {
            _restartPending = false;
            foreach (var ps in new[] { _fuse, _trail, _burst, _glitter, _flash })
            {
                ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            if (rocket != null)
            {
                SetRocketVisible(true);
                rocket.localPosition = _rocketRest;
                rocket.localRotation = _rocketRestRotation;
            }

            _apex = Random.Range(burstHeight.x, burstHeight.y);
            _wobble = Random.insideUnitCircle * 0.6f;
            if (fuseSeconds <= 0f && launchAfterFuse)
            {
                _trail.Play(false);
                EnterPhase(Phase.Launch);
                return;
            }

            _fuse.Play(false);
            EnterPhase(Phase.Fuse);
        }

        private void OnDisable()
        {
            _phase = Phase.Done;
        }

        private void Update()
        {
            if (!_built)
            {
                Build();
            }

            if (_restartPending)
            {
                Restart();
            }

            _phaseTime += Time.deltaTime;
            switch (_phase)
            {
                case Phase.Fuse:
                    if (launchAfterFuse && _phaseTime >= fuseSeconds)
                    {
                        _fuse.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                        _trail.Play(false);
                        EnterPhase(Phase.Launch);
                    }

                    break;

                case Phase.Launch:
                    var t = Mathf.Clamp01(_phaseTime / Mathf.Max(0.01f, riseSeconds));
                    if (rocket != null)
                    {
                        // Accelerates off the ground, drifting slightly sideways.
                        var rise = t * t;
                        rocket.localPosition = _rocketRest + new Vector3(_wobble.x * rise, _apex * rise, _wobble.y * rise);
                    }

                    if (t >= 1f)
                    {
                        Burst();
                        EnterPhase(Phase.Burst);
                    }

                    break;

                case Phase.Burst:
                    if (!_fuse.IsAlive(false) && !_trail.IsAlive(false) && !_burst.IsAlive(true))
                    {
                        EnterPhase(Phase.Done);
                    }

                    break;
            }
        }

        private void EnterPhase(Phase phase)
        {
            _phase = phase;
            _phaseTime = 0f;
        }

        private void Burst()
        {
            _trail.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            var top = rocket != null ? rocket.localPosition : _rocketRest + Vector3.up * _apex;
            // Hidden rather than deactivated: the trail sparks are its children and must live on.
            SetRocketVisible(false);

            _burst.transform.localPosition = top;

            var a = PickColor();
            var b = PickColor();
            var main = _burst.main;
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);

            EmitOnce(_burst, burstCount);
            EmitOnce(_glitter, glitterCount);
            EmitOnce(_flash, 1);
        }

        private void SetRocketVisible(bool visible)
        {
            foreach (var r in _rocketRenderers)
            {
                if (r != null)
                {
                    r.enabled = visible;
                }
            }
        }

        private Color PickColor() =>
            burstColors != null && burstColors.Length > 0 ? burstColors[Random.Range(0, burstColors.Length)] : Color.white;

        private static void EmitOnce(ParticleSystem ps, int count)
        {
            // Stopped-but-simulating: emitted particles live out their lifetime and IsAlive turns false after.
            ps.Play(false);
            ps.Emit(count);
            ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }

        #region Particle setup

        private ParticleSystem CreateSystem(string name, Transform parent, Vector3 localPosition, System.Action<ParticleSystem> configure)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            go.layer = gameObject.layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 1f;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = sparkMaterial;
            renderer.trailMaterial = sparkMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            configure(ps);
            go.SetActive(true);
            ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        private void ConfigureFuse(ParticleSystem ps)
        {
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f * particleSize, 0.09f * particleSize);
            main.startColor = FuseColor;
            main.gravityModifier = 0.6f;
            main.maxParticles = 200;

            var emission = ps.emission;
            emission.rateOverTime = 70f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 40f;
            shape.radius = 0.02f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            FadeOut(ps);
        }

        private void ConfigureTrail(ParticleSystem ps)
        {
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f * particleSize, 0.16f * particleSize);
            main.startColor = TrailColor;
            main.gravityModifier = 0.15f;
            main.maxParticles = 300;
            // The rocket moves, so trail sparks stay where they were emitted. VfxObject is the floating-origin-safe world.
            main.simulationSpace = ParticleSystemSimulationSpace.Custom;
            main.customSimulationSpace = Vfx.VfxObject != null ? Vfx.VfxObject.transform : null;
            if (main.customSimulationSpace == null)
            {
                main.simulationSpace = ParticleSystemSimulationSpace.World;
            }

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 12f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.05f;

            FadeOut(ps);
            ShrinkOut(ps);
        }

        private void ConfigureBurst(ParticleSystem ps)
        {
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(burstLifetime.x, burstLifetime.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(burstSpeed.x, burstSpeed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f * particleSize, 0.24f * particleSize);
            main.gravityModifier = 0.35f;
            main.maxParticles = Mathf.Max(1, burstCount);

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.1f;

            // Drag, so the shell opens fast then hangs.
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 0f;
            limit.dampen = 0.06f;

            var trails = ps.trails;
            trails.enabled = true;
            trails.ratio = 1f;
            trails.lifetime = 0.25f;
            trails.dieWithParticles = true;
            trails.inheritParticleColor = true;
            trails.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            FadeOut(ps);
            ShrinkOut(ps);
        }

        private void ConfigureGlitter(ParticleSystem ps)
        {
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f * particleSize, 0.09f * particleSize);
            main.startColor = new Color(1f, 0.95f, 0.8f);
            main.gravityModifier = 0.5f;
            main.maxParticles = 200;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.3f;

            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 0f;
            limit.dampen = 0.05f;

            // Twinkle.
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.4f;
            noise.frequency = 2f;
            noise.sizeAmount = 1f;

            FadeOut(ps);
        }

        private void ConfigureFlash(ParticleSystem ps)
        {
            var main = ps.main;
            main.startLifetime = 0.18f;
            main.startSpeed = 0f;
            main.startSize = 3.5f * particleSize;
            main.startColor = new Color(1f, 0.95f, 0.85f, 0.8f);
            main.maxParticles = 1;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = false;

            FadeOut(ps);
        }

        private static void FadeOut(ParticleSystem ps)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = gradient;
        }

        private static void ShrinkOut(ParticleSystem ps)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
        }

        #endregion
    }
}
