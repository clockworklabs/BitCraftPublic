using BitCraft;
using UnityEngine;

public class EnemyAnimationSpeedometer : MonoBehaviour
{
    [SerializeField]
    private Animator _animator;

    [SerializeField]
    private string _speedParameter;

    [SerializeField]
    private string _turnParameter;

    [SerializeField]
    private float _turnNormalizingValue = 0.01f;

    [SerializeField]
    private float _turnAnimatorMaxValue = 0.5f;

    private Vector3 _lastFramePos;

    private Vector3 _lastFrameForward;

    void Start()
    {
        if (_animator == null)
        {
            enabled = false;
            return;
        }

        _lastFramePos = gameObject.transform.position;
        _lastFrameForward = gameObject.transform.forward;

        _animator.SetFloat(_speedParameter, 0f);
        _animator.SetFloat(_turnParameter, 0f);

        FloatingOriginManager.OriginShifted += FloatingOriginManager_OnOriginShifted;
    }

    private float _minSpeed = 0f;
    private float _maxSpeed = 0f;

    private float MinSpeed
    {
        get
        {
            if (_minSpeed == 0f)
            {
                var pet = GetComponent<PetEntityPathfinding>();
                if (pet != null)
                {
                    _minSpeed = pet.MinMaxSpeed.x;
                    return _minSpeed;
                }

                var enemy = GetComponent<EnemyEntity>();
                if (enemy == null)
                {
                    enabled = false;
                    return 0f;
                }
                _minSpeed = enemy.State?.Description.MinSpeed ?? 0f;
            }
            return _minSpeed;
        }
    }

    private float MaxSpeed
    {
        get
        {
            if (_maxSpeed == 0f)
            {
                var pet = GetComponent<PetEntityPathfinding>();
                if (pet != null)
                {
                    _maxSpeed = pet.MinMaxSpeed.y;
                    return _maxSpeed;
                }

                var enemy = GetComponent<EnemyEntity>();
                if (enemy == null)
                {
                    enabled = false;
                    return 1f;
                }
                _maxSpeed = enemy.State?.Description.MaxSpeed ?? 0f;
            }
            return _maxSpeed;
        }
    }


    void Update()
    {
        var absSpeed = Vector3.Magnitude(gameObject.transform.position - _lastFramePos) / Time.deltaTime;
        var speed = absSpeed > MinSpeed ?
            // Find % between walk and run
            (0.5f + (absSpeed - MinSpeed) / (MaxSpeed - MinSpeed) * 0.5f) :
            // Find % between idle and walk
            absSpeed / MinSpeed * 0.5f;
        _animator.SetFloat(_speedParameter, speed, 0.25f, Time.deltaTime);

        var rotationSpeed = Vector3.SignedAngle(_lastFrameForward, gameObject.transform.forward, Vector3.up) / Time.deltaTime;
        _animator.SetFloat(_turnParameter, Mathf.Clamp(rotationSpeed * _turnNormalizingValue, -1f, 1f) * _turnAnimatorMaxValue, 0.15f, Time.deltaTime);

        _lastFramePos = gameObject.transform.position;
        _lastFrameForward = gameObject.transform.forward;
    }

    private void FloatingOriginManager_OnOriginShifted(Vector3 offsetDelta)
    {
        _lastFramePos += offsetDelta;
    }
}