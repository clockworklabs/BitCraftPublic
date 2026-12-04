using BitCraft.VFX.Emitters;
using UnityEngine;

namespace BitCraft.VFX
{
    public class WakeSpawner : VFXSourceBehaviour
    {
        public enum Mode
        {
            Boat,
            Player,
            Mount
        }

        [SerializeField]
        private VfxReference _wakeVfx;

        [SerializeField]
        private Mode _mode;

        [SerializeField]
        private SailBillowVfx _billow;

        private Player _player;
        private DeployableEntity _mount;
        private MoveDetector _moveDetector;
        private VfxInstance _currentWakeVfx;
        private WakeController _currentWakeController;
        private bool _debugMode;

        private const float TrailFrontWidthBoat = 0.2f;
        private const float TrailFrontWidthPlayer = 0.15f;

        public override bool ListenForUpdates => true;

        public override void OnEnable()
        {
            _debugMode = SpacetimeService.conn == null;

            if (_mode == Mode.Player)
            {
                _player = GameObject.GetComponentInParent<Player>();
                _moveDetector = new MoveDetector(Transform, 0.5f, 0.0f);
            }
            else if (_mode == Mode.Mount)
            {
                _mount = GameObject.GetComponentInParent<DeployableEntity>();
                _moveDetector = new MoveDetector(_mount.DriverSlot, 0.5f, 0.0f);
            }
            else
            {
                _moveDetector = new MoveDetector(Transform, 0.5f, 0.0f);
            }
        }

        public override void OnDisable()
        {
            if (_currentWakeVfx != null)
            {
                _currentWakeVfx.StopAndRelease();
                _currentWakeVfx = null;
            }
            _currentWakeController = null;
        }

        public override string GetDescription()
        {
            return "Spawns a new wake every time this object moves on water. Stops the current wake from emitting when " +
                   "this object stops.";
        }

        public override void Update()
        {
            _moveDetector.Update(Time.deltaTime);
            UpdateFx();

            if (_currentWakeController != null && _billow != null)
            {
                _currentWakeController.SetWindAlignment(_billow.AlignmentFactor);
            }
        }

        private void UpdateFx()
        {
            // The player may be missing before parenting or during teardown.
            var isOnWater = _mode == Mode.Mount
                ? !_debugMode && _mount != null && _mount.EntityId != 0
                    && _mount.IsSwimming && _mount.Description?.Pathfinding?.CanSwim == true
                : _mode != Mode.Player || _debugMode || (_player != null && _player.IsSwimming);
            var shouldPlay = _moveDetector.IsMoving && isOnWater;

            if (shouldPlay && _currentWakeVfx == null)
            {
                _currentWakeVfx = Vfx.CreateInstance(_wakeVfx, GameObject);
                _currentWakeVfx.Play(_moveDetector.Transform.position, _moveDetector.Transform.rotation, Vector3.one);
                _currentWakeVfx.Follow(_moveDetector.Transform, false);

                _currentWakeController = _currentWakeVfx.GetComponent<WakeController>();
                _currentWakeController.Emit(_mode == Mode.Player ? TrailFrontWidthPlayer : TrailFrontWidthBoat);
            }

            else if (!shouldPlay && _currentWakeVfx != null)
            {
                _currentWakeVfx.Unfollow();
                _currentWakeController.Stop(_moveDetector.SmoothedVelocity, _currentWakeVfx);
                _currentWakeController = null;
                _currentWakeVfx = null;
            }
        }
    }
}