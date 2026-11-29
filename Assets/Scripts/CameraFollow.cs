using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] InertiaCalculator inertia;
    [SerializeField] float smoothTime = 0.12f;

    [Header("Vibración por inercia")]
    [SerializeField] float inertiaShakeAmplitude = 0.15f;
    [Tooltip("Vibración con inercia mortal (> 8 s en el aire).")]
    [SerializeField] float lethalShakeAmplitude = 0.35f;
    [SerializeField] float shakeFrequency = 25f;

    Vector3 followPos;
    Vector3 velocity;
    float impulseAmplitude;
    float impulseTimer;
    float impulseDuration;

    void Start()
    {
        if (target != null)
            followPos = new Vector3(target.position.x, target.position.y, transform.position.z);
        else
            followPos = transform.position;
    }

    void LateUpdate()
    {
        if (target != null)
        {
            Vector3 goal = new Vector3(target.position.x, target.position.y, transform.position.z);
            followPos = Vector3.SmoothDamp(followPos, goal, ref velocity, smoothTime);
        }

        float amplitude = 0f;
        if (inertia != null && inertia.HasLethalInertia)
            amplitude = lethalShakeAmplitude;
        else if (inertia != null && inertia.HasHighInertia)
            amplitude = inertiaShakeAmplitude;

        if (impulseTimer > 0f)
        {
            impulseTimer -= Time.deltaTime;
            amplitude = Mathf.Max(amplitude, impulseAmplitude * (impulseTimer / impulseDuration));
        }

        Vector3 offset = Vector3.zero;
        if (amplitude > 0f)
        {
            float t = Time.time * shakeFrequency;
            offset.x = (Mathf.PerlinNoise(t, 0f) - 0.5f) * 2f * amplitude;
            offset.y = (Mathf.PerlinNoise(0f, t) - 0.5f) * 2f * amplitude;
        }

        transform.position = followPos + offset;
    }

    public void Shake(float duration, float amplitude)
    {
        impulseDuration = Mathf.Max(duration, 0.01f);
        impulseTimer = impulseDuration;
        impulseAmplitude = amplitude;
    }

    public void SnapToTarget()
    {
        if (target == null) return;
        followPos = new Vector3(target.position.x, target.position.y, transform.position.z);
        velocity = Vector3.zero;
    }
}
