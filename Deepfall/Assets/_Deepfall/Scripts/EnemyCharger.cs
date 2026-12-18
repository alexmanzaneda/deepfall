using System.Collections.Generic;
using UnityEngine;

// Enemigo 2: depredador que embiste. Es una máquina de estados:
//   Patrolling → nada en ochos en su sitio hasta que la nave se acerca
//   Approaching → se lanza a por la nave, rodeándola, hasta colocarse delante
//   Stalking   → da vueltas delante de la nave sin parar, como un tiburón que tantea
//   Warning    → se congela, abre las fauces y marca en rojo por dónde va a pasar.
//                Al principio sigue apuntando a la nave; el blanco solo se fija al final.
//   Charging   → embiste en línea recta hacia el punto fijado
//   Returning  → si ha fallado y le quedan ataques, adelanta a la nave por un lado y vuelve
//   Stunned    → si le das varias veces durante el aviso, se aturde y no embiste
// Solo está quieto en Warning: el contraste con el resto del tiempo es lo que avisa del ataque.
[RequireComponent(typeof(Health))]
public class EnemyCharger : MonoBehaviour
{
    enum State { Patrolling, Approaching, Stalking, Warning, Charging, Returning, Stunned }

    [Header("Patrulla")]
    [Tooltip("Tamaño del ocho que dibuja mientras espera")]
    public Vector2 patrolSize = new Vector2(3f, 1.2f);
    [Tooltip("Vueltas por segundo de la patrulla")]
    public float patrolSpeed = 0.35f;

    [Header("Acecho")]
    [Tooltip("Distancia en Z a la que detecta la nave y va a por ella")]
    public float detectDistance = 70f;

    [Tooltip("Distancia a la que se mantiene delante de la nave mientras la acecha")]
    public float holdDistance = 24f;

    [Tooltip("Velocidad (respecto a la nave) a la que se acerca al detectarla")]
    public float approachSpeed = 14f;

    [Tooltip("Segundos que acecha antes del aviso (varía un poco en cada uno)")]
    public float stalkTime = 1.8f;

    [Tooltip("Lo rápido que sigue su trayectoria. Más bajo = movimientos más amplios y perezosos")]
    public float followSpeed = 2.5f;

    [Tooltip("Radio medio de las vueltas alrededor de la nave")]
    public float orbitRadius = 6f;

    [Tooltip("Velocidad de giro alrededor de la nave, en radianes por segundo")]
    public float orbitSpeed = 1.6f;

    [Tooltip("Si hay varios acechando a la vez, distancia a la que empiezan a apartarse unos de otros")]
    public float separation = 7f;

    [Header("Embestida")]
    [Tooltip("Segundos de aviso antes de embestir")]
    public float warningTime = 1.1f;

    [Tooltip("Últimos segundos del aviso en los que el blanco ya está fijado")]
    public float lockTime = 0.4f;

    [Tooltip("Velocidad de la embestida respecto a la nave")]
    public float chargeSpeed = 40f;

    [Tooltip("Embestidas que hace antes de marcharse")]
    public int maxCharges = 2;

    [Tooltip("Velocidad (respecto a la nave) a la que la adelanta para volver a atacar")]
    public float returnSpeed = 20f;

    [Header("Aturdimiento")]
    [Tooltip("Impactos durante el aviso que cancelan la embestida")]
    public int hitsToStun = 3;
    public float stunTime = 1.2f;

    [Header("Decorado")]
    [Tooltip("Segundos de antelación con que ve venir una roca o columna para esquivarla")]
    public float lookAheadTime = 0.8f;
    [Tooltip("Fuerza con la que se aparta del decorado")]
    public float avoidStrength = 7f;
    [Tooltip("Daño que se hace al estrellarse contra el decorado en plena embestida")]
    public int crashDamage = 5;
    public GameObject crashEffect;
    [Tooltip("Vacío = el sonido de impacto genérico")]
    public AudioClip crashSound;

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

    const float WindUp = 3f;        // lo que retrocede para coger impulso
    const float GoneBehind = -15f;  // la cámara está 10 por detrás de la nave: aquí ya no se ve

    State state;
    float stateTime;             // segundos en el estado actual
    float ahead;                 // distancia en Z a la nave; positiva = delante
    Vector2 side;                // posición en X/Y
    Vector2 swimVelocity;        // velocidad en X/Y; la usa SmoothDamp y sirve para inclinarse
    Vector2 chargeFrom, chargeTo;
    float jaw;                   // 0 = fauces cerradas, 1 = abiertas
    float tailPhase;             // fase de la onda de la cola
    bool engaged;                // ya persigue a la nave

    Health health;
    Material[] normalMaterials;  // para devolver las partes brillantes a su color tras el aviso
    Vector3 home;                // centro de la patrulla
    Vector3 lastPosition;
    float seed;                  // cada uno con su ruido, para que no se muevan todos igual
    float orbitAngle, orbitDirection;
    float myStalkTime;
    int chargesDone, hitsTaken;
    float returnSide;            // por qué lado (−1 o 1) adelanta a la nave al volver
    Vector2 avoid;               // desvío para esquivar el decorado; se suma al punto que persigue

    // Para detectar el decorado. Son 'static' y se reutilizan: las versiones NonAlloc de las
    // consultas de física escriben en un array nuestro en vez de crear uno nuevo cada frame.
    static readonly RaycastHit[] sweepHits = new RaycastHit[16];
    static readonly Collider[] overlaps = new Collider[16];
    CapsuleCollider body;
    float bodyRadius;
    float headOffset;            // distancia en Z local del centro a la esfera delantera de la cápsula

    void Awake()
    {
        health = GetComponent<Health>();
        body = GetComponent<CapsuleCollider>();
        bodyRadius = body.radius;
        headOffset = body.center.z + body.height * 0.5f - body.radius;
        normalMaterials = new Material[glowParts.Length];
        for (int i = 0; i < glowParts.Length; i++) normalMaterials[i] = glowParts[i].sharedMaterial;
    }

    void OnEnable()
    {
        all.Add(this);
        health.Damaged += OnDamaged;
    }

    void OnDisable()
    {
        all.Remove(this);
        health.Damaged -= OnDamaged;
    }

    void Start()
    {
        home = transform.position;
        lastPosition = home;
        side = home;
        seed = Random.value * 100f;
        orbitAngle = Random.value * Mathf.PI * 2f;
        orbitDirection = Random.value < 0.5f ? -1f : 1f;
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
                case State.Patrolling: Patrol(ship); break;
                case State.Approaching: Approach(ship); break;
                case State.Stalking: Stalk(ship); break;
                case State.Warning: Warn(ship); break;
                case State.Charging: Charge(ship); break;
                case State.Returning: Return(ship); break;
                case State.Stunned: Stun(ship); break;
            }
        }
        Animate();
        lastPosition = transform.position;
    }

    void ChangeState(State next)
    {
        state = next;
        stateTime = 0f;
    }

    // ---------- estados ----------

    void Patrol(Transform ship)
    {
        // Un ocho (curva de Lissajous): en X va a una velocidad y en Y al doble.
        float t = (Time.time + seed) * patrolSpeed * Mathf.PI * 2f;
        Vector3 offset = new Vector3(Mathf.Sin(t) * patrolSize.x, Mathf.Sin(2f * t) * patrolSize.y, Mathf.Cos(t) * 1.5f);
        transform.position = home + offset;
        side = transform.position;
        FaceMovement(4f);

        ahead = transform.position.z - ship.position.z;
        // Con menos de 5 la nave ya ha pasado (o hemos reaparecido en un checkpoint posterior).
        if (ahead > detectDistance || ahead < 5f) return;

        engaged = true;
        ChangeState(State.Approaching);
    }

    void Approach(Transform ship)
    {
        // 'ahead' es relativo a la nave: al bajarlo, la criatura nada hacia ella.
        ahead = Mathf.MoveTowards(ahead, holdDistance, approachSpeed * Time.deltaTime);
        LookAhead(ship);
        Orbit(ship);
        Place(ship);
        PushOut(ship);
        FaceShip(ship, 5f);
        if (ahead <= holdDistance + 0.5f) StartStalking();
    }

    void StartStalking()
    {
        ChangeState(State.Stalking);
        myStalkTime = stalkTime * Random.Range(0.8f, 1.3f);
    }

    void Stalk(Transform ship)
    {
        // Se acerca y se aleja un poco, como si tanteara.
        float target = holdDistance + Mathf.Sin((Time.time + seed) * 0.9f) * 3f;
        ahead = Mathf.MoveTowards(ahead, target, 10f * Time.deltaTime);
        LookAhead(ship);
        Orbit(ship);
        Place(ship);
        PushOut(ship);
        FaceShip(ship, 5f);
        // Si otro ya está avisando, espera su turno: así los ataques salen de uno en uno.
        if (stateTime >= myStalkTime && !SomeoneWarning()) StartWarning(ship);
    }

    static bool SomeoneWarning()
    {
        foreach (var other in all)
            if (other.state == State.Warning) return true;
        return false;
    }

    void StartWarning(Transform ship)
    {
        ChangeState(State.Warning);
        hitsTaken = 0;
        chargeFrom = side;  // sale de donde le pille la vuelta: muchas veces, en diagonal
        chargeTo = ship.position;
        SetGlow(true);
        lane.gameObject.SetActive(true);
        Sfx.Play(warningSound);
        CameraShake.Shake(0.15f, 0.3f);
    }

    void Warn(Transform ship)
    {
        float t = Mathf.Clamp01(stateTime / warningTime);
        bool locked = stateTime >= warningTime - lockTime;

        // Hasta los últimos instantes sigue apuntando a la nave, con un poco de retraso.
        // Apartarse en cuanto sale la franja no basta: hay que hacerlo en el momento justo.
        if (!locked)
            chargeTo = Vector2.Lerp(chargeTo, ship.position, 6f * Time.deltaTime);

        // Quieto, retrocede un poco para coger impulso y tiembla cada vez más
        // (y mucho más cuando ya ha fijado el blanco).
        ahead = holdDistance + WindUp * t;
        float tremble = locked ? 0.35f : 0.15f * t;
        side = chargeFrom + new Vector2(Mathf.Sin(stateTime * 55f), Mathf.Cos(stateTime * 47f)) * tremble;
        Place(ship);
        Vector3 target = new Vector3(chargeTo.x, chargeTo.y, ship.position.z);
        TurnTowards(target - transform.position, 14f);

        // La franja crece desde la criatura hasta la altura de la nave. No más allá: la cámara
        // está detrás y taparía la pantalla.
        // Si hay una roca o columna en medio, la franja se corta en ella: el jugador ve que
        // la criatura se va a estrellar y que detrás está a salvo.
        Vector3 toTarget = target - transform.position;
        lane.rotation = Quaternion.LookRotation(toTarget);
        float length = toTarget.magnitude;
        if (SweepSolid(transform.position, toTarget / length, length, out RaycastHit block) && block.distance > 0f)
            length = block.distance + bodyRadius;
        lane.localScale = new Vector3(1f, 1f, length * Mathf.SmoothStep(0.05f, 1f, t * 2f));

        if (stateTime < warningTime) return;
        lane.gameObject.SetActive(false);
        transform.rotation = Quaternion.LookRotation(target - transform.position);
        ChangeState(State.Charging);
        Sfx.Play(chargeSound);
    }

    void Charge(Transform ship)
    {
        Vector3 headBefore = Head();
        ahead -= chargeSpeed * Time.deltaTime;

        // Parte del camino recorrida: 0 al salir, 1 al llegar a la altura de la nave.
        // LerpUnclamped permite pasar de 1, así la criatura sigue recto después de cruzarse.
        float progress = 1f - ahead / (holdDistance + WindUp);
        side = Vector2.LerpUnclamped(chargeFrom, chargeTo, progress);
        Place(ship);

        // Barremos con una esfera el tramo que ha recorrido la cabeza en este frame. Comprobar solo
        // la posición final no basta: a esta velocidad podría saltarse una columna fina.
        Vector3 move = Head() - headBefore;
        float step = move.magnitude;
        if (step > 0.0001f && SweepSolid(headBefore, move / step, step, out RaycastHit hit))
        {
            Crash(hit, headBefore);
            return;
        }

        if (ahead > GoneBehind) return;
        chargesDone++;
        SetGlow(false);
        if (chargesDone >= maxCharges || !GameManager.IsPlaying)
        {
            Destroy(gameObject);
            return;
        }
        // Ha fallado (o ha acertado y sigue vivo): da la vuelta fuera de cámara y vuelve.
        returnSide = side.x >= ship.position.x ? 1f : -1f;
        swimVelocity = Vector2.zero;
        ChangeState(State.Returning);
    }

    void Return(Transform ship)
    {
        ahead += returnSpeed * Time.deltaTime;
        LookAhead(ship);

        // Mientras está a la altura de la nave pasa bien abierto por un lado, para no chocar.
        // Una vez delante, vuelve a sus vueltas de acecho.
        if (ahead < 4f)
        {
            Vector2 target = (Vector2)ship.position + new Vector2(returnSide * 10f, 3f) + avoid;
            side = Vector2.SmoothDamp(side, target, ref swimVelocity, 0.3f);
        }
        else Orbit(ship);
        Place(ship);
        PushOut(ship);

        // Mientras adelanta a la nave nada hacia delante; al colocarse, se da la vuelta y la encara.
        if (ahead < holdDistance * 0.6f) FaceMovement(6f);
        else FaceShip(ship, 4f);

        if (ahead >= holdDistance) StartStalking();
    }

    void Stun(Transform ship)
    {
        // Retrocede dando tumbos y con la cola casi parada.
        ahead += 6f * Time.deltaTime * (1f - stateTime / stunTime);
        side += swimVelocity * Time.deltaTime;
        swimVelocity = Vector2.Lerp(swimVelocity, Vector2.zero, 3f * Time.deltaTime);
        Place(ship);
        PushOut(ship);
        transform.rotation *= Quaternion.Euler(0f, 0f, 260f * Time.deltaTime * (1f - stateTime / stunTime));

        if (stateTime < stunTime) return;
        // Si se ha estrellado cerca de la nave, no vuelve a su sitio atravesándola: la adelanta por un lado.
        if (ahead < holdDistance * 0.6f)
        {
            returnSide = side.x >= ship.position.x ? 1f : -1f;
            ChangeState(State.Returning);
        }
        else StartStalking();
    }

    // Embestida contra una roca o columna: no puede girar, así que se la come.
    // Queda aturdida y recibe daño (puede morir). Esconderse detrás del decorado es una táctica.
    void Crash(RaycastHit hit, Vector3 head)
    {
        // Si ya estaba tocando al empezar el barrido, la física no da punto de contacto: usamos la cabeza.
        Vector3 point = hit.distance > 0f ? hit.point : head;
        if (crashEffect != null) Instantiate(crashEffect, point, Quaternion.identity);
        Sfx.Play(crashSound != null ? crashSound : Sfx.Bank.impact);
        CameraShake.Shake(0.3f, 0.3f);

        SetGlow(false);
        // Rebota hacia fuera del obstáculo (solo en X/Y: en Z va pegada a la nave).
        Vector2 bounce = new Vector2(hit.normal.x, hit.normal.y);
        swimVelocity = (bounce.sqrMagnitude > 0.01f ? bounce.normalized : Random.insideUnitCircle.normalized) * 6f;
        ChangeState(State.Stunned);

        // Lo último, porque si este golpe la mata se destruye y ya no hay nada más que hacer.
        health.TakeDamage(crashDamage);
    }

    // Recibir daño durante el aviso: a los 'hitsToStun' impactos, se cancela la embestida.
    void OnDamaged()
    {
        if (state != State.Warning || ++hitsTaken < hitsToStun) return;

        lane.gameObject.SetActive(false);
        SetGlow(false);
        swimVelocity = Random.insideUnitCircle.normalized * 4f;
        ChangeState(State.Stunned);
        CameraShake.Shake(0.2f, 0.2f);
    }

    // ---------- movimiento ----------

    // Persigue un punto que da vueltas alrededor de la nave. Como el punto nunca para,
    // la criatura tampoco, aunque la nave esté quieta.
    void Orbit(Transform ship)
    {
        // Perlin noise: un "aleatorio suave" entre 0 y 1 que cambia poco a poco.
        // Varía la velocidad de giro y el radio para que no parezca un satélite.
        float n1 = Mathf.PerlinNoise(seed, Time.time * 0.4f);
        float n2 = Mathf.PerlinNoise(seed + 37f, Time.time * 0.5f);
        orbitAngle += orbitDirection * orbitSpeed * (0.5f + n1) * Time.deltaTime;
        float radius = orbitRadius * (0.7f + 0.6f * n2);

        // Elipse más ancha que alta, porque la pantalla también lo es.
        Vector2 offset = new Vector2(Mathf.Cos(orbitAngle), Mathf.Sin(orbitAngle) * 0.6f) * radius;
        Vector2 target = (Vector2)ship.position + offset + AvoidOthers() + avoid;
        target.x = Mathf.Clamp(target.x, -12f, 12f);
        target.y = Mathf.Clamp(target.y, -7f, 7f);

        // SmoothDamp: como un Lerp, pero acelera y frena con suavidad y nos da la velocidad.
        side = Vector2.SmoothDamp(side, target, ref swimVelocity, 1f / followSpeed);
    }

    // Todos persiguen a la misma nave: sin esto, una fila de tres acabaría siendo uno encima de otro.
    // Cada vecino cercano empuja el punto que seguimos hacia el lado contrario, más cuanto más cerca.
    Vector2 AvoidOthers()
    {
        Vector2 push = Vector2.zero;
        int me = all.IndexOf(this);
        for (int i = 0; i < all.Count; i++)
        {
            if (i == me || !all[i].engaged) continue;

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

    // ---------- decorado ----------
    //
    // El depredador tiene un Rigidbody cinemático y el decorado no tiene Rigidbody (es estático).
    // Entre esos dos Unity no calcula choques, así que se atravesarían: lo comprobamos a mano
    // con consultas de física (barridos y solapamientos).

    // "Sólido" = lo que hace daño a la nave al chocar: cuelga de "Solid", que tiene ContactDamage,
    // y es estático. Con eso quedan fuera enemigos, la nave, ítems y rayos (tienen Rigidbody o son triggers).
    static bool IsSolid(Collider c) =>
        !c.isTrigger && c.attachedRigidbody == null && c.GetComponentInParent<ContactDamage>() != null;

    // Mueve una esfera del tamaño del cuerpo desde 'from' y devuelve el primer sólido que toca.
    // Si ya lo tocaba al salir, la física lo devuelve con distance = 0.
    bool SweepSolid(Vector3 from, Vector3 direction, float distance, out RaycastHit closest)
    {
        int count = Physics.SphereCastNonAlloc(from, bodyRadius, direction, sweepHits, distance,
                                               Physics.AllLayers, QueryTriggerInteraction.Ignore);
        closest = default;
        bool found = false;
        for (int i = 0; i < count; i++)
        {
            if (!IsSolid(sweepHits[i].collider)) continue;
            if (!found || sweepHits[i].distance < closest.distance) closest = sweepHits[i];
            found = true;
        }
        return found;
    }

    // Mira un poco por delante en la dirección en que se mueve de verdad (incluido el avance del
    // raíl, que es lo que le echa las columnas encima). Si viene algo, calcula un desvío.
    void LookAhead(Transform ship)
    {
        Vector2 push = Vector2.zero;
        Vector3 velocity = (transform.position - lastPosition) / Mathf.Max(Time.deltaTime, 0.0001f);
        float speed = velocity.magnitude;
        float distance = speed * lookAheadTime + 1f;

        if (speed > 0.1f && SweepSolid(transform.position, velocity / speed, distance, out RaycastHit hit)
            && hit.distance > 0f)
        {
            // La normal dice hacia dónde "mira" la superficie: nos apartamos en esa dirección.
            Vector2 away = new Vector2(hit.normal.x, hit.normal.y);
            // De frente contra una pared la normal casi no tiene X/Y: huimos hacia la nave, porque
            // por donde pasa ella siempre hay hueco (el raíl cruza los arcos y las costillas por el medio).
            if (away.sqrMagnitude < 0.25f) away = (Vector2)ship.position - side;
            float urgency = 1f - hit.distance / distance; // 0 = lejos, 1 = encima
            push = away.normalized * avoidStrength * (0.3f + urgency);
        }
        // Suavizado: así no da tirones cuando el barrido toca y deja de tocar en frames seguidos.
        avoid = Vector2.Lerp(avoid, push, 6f * Time.deltaTime);
    }

    // Último recurso: si a pesar del desvío ha quedado metida en el decorado, la sacamos.
    // ComputePenetration dice en qué dirección y cuánto hay que moverla para separarla.
    void PushOut(Transform ship)
    {
        int count = Physics.OverlapSphereNonAlloc(transform.position, body.height, overlaps,
                                                  Physics.AllLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider other = overlaps[i];
            if (!IsSolid(other)) continue;
            if (!Physics.ComputePenetration(body, transform.position, transform.rotation,
                                            other, other.transform.position, other.transform.rotation,
                                            out Vector3 direction, out float depth)) continue;

            // Solo podemos movernos en X/Y. Si la salida es casi toda en Z, vamos hacia la nave.
            Vector2 flat = new Vector2(direction.x, direction.y);
            if (flat.sqrMagnitude < 0.09f) flat = ((Vector2)ship.position - side).normalized * 0.3f;
            // Proyectada en X/Y la salida es más corta: hay que moverse más para separarse lo mismo.
            side += flat.normalized * (depth / flat.magnitude);
            swimVelocity = Vector2.zero;
            Place(ship);
        }
    }

    // Centro de la esfera delantera de la cápsula: la parte que choca primero al embestir.
    Vector3 Head() => transform.TransformPoint(0f, 0f, headOffset);

    // ---------- orientación ----------

    // Mira a la nave, pero con la cabeza girada hacia donde nada y el cuerpo inclinado en las
    // curvas: vigila a su presa mientras la rodea.
    void FaceShip(Transform ship, float turnSpeed)
    {
        Vector3 toShip = (ship.position - transform.position).normalized;
        Vector3 swim = new Vector3(swimVelocity.x, swimVelocity.y, 0f) * 0.12f;
        TurnTowards(toShip + swim, turnSpeed, -swimVelocity.x * 4f);
    }

    // Mira hacia donde se mueve (sabe su velocidad comparando con la posición del frame anterior).
    void FaceMovement(float turnSpeed)
    {
        Vector3 velocity = transform.position - lastPosition;
        if (velocity.sqrMagnitude > 0.000001f) TurnTowards(velocity, turnSpeed);
    }

    void TurnTowards(Vector3 direction, float turnSpeed, float roll = 0f)
    {
        if (direction.sqrMagnitude < 0.0001f) return;
        Quaternion goal = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, 0f, Mathf.Clamp(roll, -30f, 30f));
        transform.rotation = Quaternion.Slerp(transform.rotation, goal, turnSpeed * Time.deltaTime);
    }

    // ---------- visual ----------

    void SetGlow(bool warning)
    {
        for (int i = 0; i < glowParts.Length; i++)
            glowParts[i].sharedMaterial = warning ? warningMaterial : normalMaterials[i];
    }

    void Animate()
    {
        bool open = state == State.Warning || state == State.Charging;
        jaw = Mathf.MoveTowards(jaw, open ? 1f : 0f, 4f * Time.deltaTime);
        upperJaw.localRotation = Quaternion.Euler(-jawAngle * jaw, 0f, 0f);
        lowerJaw.localRotation = Quaternion.Euler(jawAngle * jaw, 0f, 0f);

        // Cada segmento de la cola repite el giro del anterior con retraso: parece una onda.
        // Va más rápida cuanto más deprisa nada; en el aviso casi se para (está en tensión).
        float speed = state switch
        {
            State.Charging => 22f,
            State.Returning => 16f,
            State.Warning => 2f,
            State.Stunned => 1.5f,
            _ => 6f + swimVelocity.magnitude * 1.5f,
        };
        // Se acumula la fase en vez de usar Time.time * speed: así, al cambiar de velocidad,
        // la cola no pega saltos.
        tailPhase += speed * Time.deltaTime;
        for (int i = 0; i < tail.Length; i++)
            tail[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(tailPhase - i * 0.9f) * 16f, 0f);
    }
}
