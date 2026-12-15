using UnityEngine;
using UnityEngine.InputSystem;

// Barrel roll con Espacio: una vuelta completa con impulso lateral e invulnerabilidad breve.
//
// Este script no mueve ni gira la nave: solo calcula cuánto (Angle y SideVelocity).
// Quien lo aplica es PlayerShipController, que ya escribe la posición y la inclinación en cada
// frame. Si lo hicieran los dos, uno pisaría lo que escribe el otro.
[RequireComponent(typeof(PlayerShipController), typeof(PlayerHealth))]
public class BarrelRoll : MonoBehaviour
{
    [Tooltip("Segundos que dura el giro. La nave es invulnerable durante ese tiempo")]
    public float duration = 0.6f;

    [Tooltip("Segundos desde que empieza un giro hasta que se puede hacer el siguiente")]
    public float cooldown = 1.2f;

    [Tooltip("Velocidad lateral extra al empezar el giro. Se va apagando")]
    public float push = 9f;

    [Tooltip("Objeto con las burbujas de las puntas de las aletas")]
    public Transform trail;

    // Grados que hay que sumar al alabeo de la nave. Fuera del giro es 0.
    public float Angle { get; private set; }
    // Velocidad lateral que hay que sumar a la de la nave. Fuera del giro es 0.
    public float SideVelocity { get; private set; }
    public bool IsRolling { get; private set; }

    PlayerShipController controller;
    PlayerHealth health;
    ParticleSystem[] bubbles;
    float startTime = float.NegativeInfinity;
    float direction;

    void Awake()
    {
        controller = GetComponent<PlayerShipController>();
        health = GetComponent<PlayerHealth>();
        bubbles = trail != null ? trail.GetComponentsInChildren<ParticleSystem>() : new ParticleSystem[0];
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame
            && GameManager.IsPlaying && Time.time >= startTime + cooldown)
            StartRoll();

        if (IsRolling) UpdateRoll();
    }

    void StartRoll()
    {
        IsRolling = true;
        startTime = Time.time;
        direction = controller.Side;
        health.AddInvulnerability(duration);
        foreach (var system in bubbles) system.Play();
        Sfx.Play(Sfx.Bank.barrelRoll);
    }

    void UpdateRoll()
    {
        float t = (Time.time - startTime) / duration; // de 0 a 1
        if (t >= 1f)
        {
            // 360° es la misma postura que 0°: al volver a 0 no se nota ningún salto.
            IsRolling = false;
            Angle = 0f;
            SideVelocity = 0f;
            foreach (var system in bubbles) system.Stop(); // las burbujas ya emitidas siguen vivas
        }
        else
        {
            // SmoothStep arranca y frena suave. Hacia la derecha se gira en Z negativo,
            // igual que la inclinación normal de la nave.
            Angle = -direction * 360f * Mathf.SmoothStep(0f, 1f, t);
            SideVelocity = direction * push * (1f - t);
        }
        // La estela gira con la nave y deja una espiral. No cuelga del modelo porque este se
        // apaga y enciende al parpadear, y con él se borrarían las burbujas.
        if (trail != null) trail.localRotation = Quaternion.Euler(0f, 0f, Angle);
    }
}
