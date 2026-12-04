using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class AutoDeactivate : MonoBehaviour
{
    private ParticleSystem _particleSystem;

    [SerializeField]
    private float _minimumDuration = 0;

    private long _endTime;

    private void OnEnable()
    {
        _particleSystem = GetComponent<ParticleSystem>();
        _endTime = ServerTime.CurrentTime + (long)(_minimumDuration * 1000);
    }

    private void Update()
    {
        bool end = !_particleSystem.isPlaying;
        end |= _endTime > 0 && ServerTime.CurrentTime >= _endTime;
        if (end)
        {
            _particleSystem.Stop();
            gameObject.SetActive(false);
        }
    }
}