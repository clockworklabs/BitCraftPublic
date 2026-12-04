using UnityEngine;

public class RandomOrbRotation : MonoBehaviour
{
    [Header("Rotation Speed")]
    public float maxSpeed = 90f;          // Degrees per second
    public float acceleration = 2f;       // How quickly it changes speed

    [Header("Direction Change Interval")]
    public float minInterval = 1.5f;
    public float maxInterval = 4f;

    private AxisData xAxis;
    private AxisData yAxis;
    private AxisData zAxis;

    private void Start()
    {
        xAxis = new AxisData(minInterval, maxInterval);
        yAxis = new AxisData(minInterval, maxInterval);
        zAxis = new AxisData(minInterval, maxInterval);
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        xAxis.Update(dt, acceleration);
        yAxis.Update(dt, acceleration);
        zAxis.Update(dt, acceleration);

        Vector3 rotation = new Vector3(
            xAxis.CurrentSpeed,
            yAxis.CurrentSpeed,
            zAxis.CurrentSpeed
        );

        transform.Rotate(rotation * maxSpeed * dt, Space.Self);
    }

    private class AxisData
    {
        float minInterval;
        float maxInterval;

        float timer;
        float interval;

        int direction;
        int targetDirection;

        public float CurrentSpeed { get; private set; }

        public AxisData(float min, float max)
        {
            minInterval = min;
            maxInterval = max;

            direction = Random.value > 0.5f ? 1 : -1;
            targetDirection = direction;

            interval = Random.Range(minInterval, maxInterval);
            timer = 0f;
        }

        public void Update(float deltaTime, float accel)
        {
            timer += deltaTime;

            if (timer >= interval)
            {
                timer = 0f;
                interval = Random.Range(minInterval, maxInterval);

                targetDirection *= -1; // Reverse
            }

            float targetSpeed = targetDirection;
            CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, targetSpeed, accel * deltaTime);
        }
    }
}

