using System.Collections.Generic;
using UnityEngine;

// Enemigo 3: depredador que embiste. Es una máquina de estados:
//   Waiting  → espera en su sitio hasta que la nave se acerca
//   Stalking → nada delante de la nave, copiando sus movimientos con retraso
//   Warning  → fija el blanco, abre las fauces y marca en rojo por dónde va a pasar
//   Charging → embiste en línea recta hacia el punto que había fijado
// El blanco se fija al EMPEZAR el aviso: si la nave se aparta, la embestida falla.
[RequireComponent(typeof(Health))]
public class EnemyCharger : MonoBehaviour
{
    enum State { Waiting, Stalking, Warning, Charging }

    [Header("Acecho")]
    [Tooltip("Distancia en Z a la que detecta la nave y empieza a seguirla de lado")]
    public float detectDistance = 50f;

    [Tooltip("Distancia a la que se mantiene delante de la nave mientras la acecha")]
    public float holdDistance = 24f;

    [Tooltip("Segundos que acecha antes del aviso")]
    public float stalkTime = 1.8f;

    [Tooltip("Lo rápido que copia el movimiento de la nave. Más bajo = más retraso")]
    public float followSpeed = 2.5f;

    [Tooltip("Si hay varios acechando a la vez, distancia a la que empiezan a apartarse unos de otros")]
    public float separation = 7f;

    [Header("Embestida")]
    [Tooltip("Segundos de aviso antes de embestir")]
    public float warningTime = 0.9f;

    [Tooltip("Velocidad de la embestida respecto a la nave")]
    public float chargeSpeed = 40f;

    [Header("Visual")]
    public Transform upperJaw;
    public Transform lowerJaw;
    public float jawAngle = 35f;
    [Tooltip("Segmentos de la cola, de delante a atrás")]
    public Transform[] tail;
    [Tooltip("Partes que cambian de material durante el aviso")]
    public Renderer[] glowParts;
    public Material warningMaterial;
    [Tooltip("Franja que marca la trayectoria: mide 1 de largo en Z y se estira por código")]
    public Transform lane;

    [Header("Sonido (opcional)")]
    public AudioClip warningSound;
    public AudioClip chargeSound;

    // Depredadores vivos, para que no se amontonen. Cada uno se borra de la lista al destruirse,
    // así que tampoco quedan restos de la partida anterior aunque sea estática.
    static readonly List<EnemyCharger> all = new List<EnemyCharger>();

    const float WindUp = 3f; // lo que retrocede para coger impulso

    State state;
    float stateTime;             // segundos en el estado actual
    float ahead;                 // distancia en Z a la nave; positiva = delante
    Vector2 side;                // posición en X/Y
    Vector2 chargeFrom, chargeTo;
    float jaw;                   // 0 = fauces cerradas, 1 = abiertas

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    void Start()
    {
        side = transform.position;
        lane.gameObject.SetActive(false);
    }

    // LateUpdate y no Update: nos colocamos respecto a la nave, así que esperamos a que
    // el raíl la haya movido en este frame. Si no, iríamos siempre un paso por detrás.
    void LateUpdate()
    {
        if (!PlayerTracker.TryGet(out Transform ship)) return;

        // Si la nave ya ha muerto no empezamos nada nuevo, pero una embestida a medias se acaba.
        if (GameManager.IsPlaying || state == State.Charging)
        {
            stateTime += Time.deltaTime;
            switch (state)
            {
                case State.Waiting: Wait(ship); break;
                case State.Stalking: Stalk(ship); break;
                case State.Warning: Warn(ship); break;
                case State.Charging: Charge(ship); break;
            }
        }
        Animate();
    }

    void ChangeState(State next)
    {
        state = next;
        stateTime = 0f;
    }

    void Wait(Transform ship)
    {
        ahead = transform.position.z - ship.position.z;
        // Con menos de 5 la nave ya ha pasado (o hemos reaparecido en un checkpoint posterior).
        if (ahead > detectDistance || ahead < 5f) return;

        Follow(ship);
        Place(ship);
        LookAt(ship.position);
        if (ahead <= holdDistance) ChangeState(State.Stalking);
    }

    void Stalk(Transform ship)
    {
        Follow(ship);
        ahead = Mathf.MoveTowards(ahead, holdDistance, 10f * Time.deltaTime);
        Place(ship);
        LookAt(ship.position);
        if (stateTime >= stalkTime) StartWarning(ship);
    }

    void StartWarning(Transform ship)
    {
        ChangeState(State.Warning);
        chargeFrom = side;
        chargeTo = ship.position;
        foreach (var part in glowParts) part.sharedMaterial = warningMaterial;
        lane.gameObject.SetActive(true);
        OneShotSound.Play(warningSound);
    }

    void Warn(Transform ship)
    {
        float t = Mathf.Clamp01(stateTime / warningTime);

        // Retrocede un poco, como quien coge impulso, y tiembla cada vez más.
        ahead = holdDistance + WindUp * t;
        side = chargeFrom + new Vector2(Mathf.Sin(stateTime * 55f), Mathf.Cos(stateTime * 47f)) * (0.15f * t);
        Place(ship);
        Vector3 target = new Vector3(chargeTo.x, chargeTo.y, ship.position.z);
        LookAt(target);

        // La franja crece desde la criatura hasta la altura de la nave. No más allá: la cámara
        // está detrás y taparía la pantalla.
        float length = Vector3.Distance(transform.position, target);
        lane.localScale = new Vector3(1f, 1f, length * Mathf.SmoothStep(0.05f, 1f, t * 2f));

        if (stateTime < warningTime) return;
        lane.gameObject.SetActive(false);
        ChangeState(State.Charging);
        OneShotSound.Play(chargeSound);
    }

    void Charge(Transform ship)
    {
        ahead -= chargeSpeed * Time.deltaTime;

        // Parte del camino recorrida: 0 al salir, 1 al llegar a la altura de la nave.
        // LerpUnclamped permite pasar de 1, así la criatura sigue recto después de cruzarse.
        float progress = 1f - ahead / (holdDistance + WindUp);
        side = Vector2.LerpUnclamped(chargeFrom, chargeTo, progress);
        Place(ship);

        // La cámara está 10 unidades detrás de la nave: aquí ya no se ve.
        if (ahead < -15f) Destroy(gameObject);
    }

    // Lerp con un factor pequeño en cada frame: se acerca rápido si está lejos y frena al llegar.
    void Follow(Transform ship)
    {
        Vector2 target = (Vector2)ship.position + AvoidOthers();
        side = Vector2.Lerp(side, target, followSpeed * Time.deltaTime);
    }

    // Todos persiguen a la misma nave: sin esto, una fila de tres acabaría siendo uno encima de otro.
    // Cada vecino cercano empuja el punto que seguimos hacia el lado contrario, más cuanto más cerca.
    Vector2 AvoidOthers()
    {
        Vector2 push = Vector2.zero;
        int me = all.IndexOf(this);
        for (int i = 0; i < all.Count; i++)
        {
            if (i == me || all[i].state == State.Waiting) continue;

            Vector2 away = side - all[i].side;
            float distance = away.magnitude;
            if (distance >= separation) continue;

            // Justo en el mismo sitio no hay dirección de huida: uno va a cada lado.
            Vector2 direction = distance > 0.01f ? away / distance : (me < i ? Vector2.left : Vector2.right);
            push += direction * (1.5f * (separation - distance));
        }
        return push;
    }

    void Place(Transform ship) =>
        transform.position = new Vector3(side.x, side.y, ship.position.z + ahead);

    void LookAt(Vector3 point) =>
        transform.rotation = Quaternion.LookRotation(point - transform.position);

    void Animate()
    {
        bool open = state == State.Warning || state == State.Charging;
        jaw = Mathf.MoveTowards(jaw, open ? 1f : 0f, 4f * Time.deltaTime);
        upperJaw.localRotation = Quaternion.Euler(-jawAngle * jaw, 0f, 0f);
        lowerJaw.localRotation = Quaternion.Euler(jawAngle * jaw, 0f, 0f);

        // Cada segmento de la cola repite el giro del anterior con retraso: parece una onda.
        float speed = state == State.Charging ? 22f : 6f;
        for (int i = 0; i < tail.Length; i++)
            tail[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * speed - i * 0.9f) * 16f, 0f);
    }
}
