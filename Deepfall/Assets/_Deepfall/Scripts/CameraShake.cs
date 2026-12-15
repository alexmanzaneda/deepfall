using UnityEngine;

// Sacude la cámara. Cualquier script puede llamar a CameraShake.Shake(fuerza, segundos).
public class CameraShake : MonoBehaviour
{
    static CameraShake instance;

    Vector3 basePosition;
    float strength, duration, timeLeft;

    void Awake()
    {
        instance = this;
        basePosition = transform.localPosition;
    }

    public static void Shake(float strength, float duration)
    {
        if (instance == null) return;
        instance.strength = strength;
        instance.duration = duration;
        instance.timeLeft = duration;
    }

    void Update()
    {
        if (timeLeft <= 0f) return;

        timeLeft -= Time.deltaTime;
        // La sacudida se va apagando: de 'strength' a 0.
        float amount = strength * Mathf.Clamp01(timeLeft / duration);
        Vector2 offset = Random.insideUnitCircle * amount;
        transform.localPosition = basePosition + new Vector3(offset.x, offset.y, 0f);
    }
}
