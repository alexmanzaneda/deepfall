using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Boss final: la serpiente abisal. Este script es el "cerebro": entrada, ataques, fases y muerte.
// El movimiento del cuerpo está en SerpentBody.
//
// La vida (Health) NO está en este objeto sino en el núcleo, la esfera naranja de la frente:
//   - Solo hay un collider por debajo de ese Health, así que solo se le hiere ahí, y la
//     explosión de una bomba no puede dañarlo varias veces aunque toque muchos segmentos.
//   - Health destruye su objeto al llegar a 0. Como es el núcleo, el resto del cuerpo
//     sigue existiendo y puede explotar en cadena antes de declarar la victoria.
//
// El orden -100 hace que el Awake de Boss sea el primero de la escena. Como ahí desactiva la
// serpiente, el Awake del núcleo no se ejecuta hasta Activate, y la vida aún se puede ajustar.
[DefaultExecutionOrder(-100)]
public class Boss : MonoBehaviour
{
    public enum Attack { Burst, Fan, Ring, Charge }

    // Todo lo que cambia entre las dos fases, junto y editable en el Inspector.
    [Serializable]
    public class Phase
    {
        [Tooltip("Ataques en orden; al acabar, vuelve a empezar. Es fijo para que se pueda aprender")]
        public Attack[] pattern;
        [ColorUsage(false, true)] public Color glow;
        [Tooltip("Velocidad al nadar entre ataques")]
        public float swimSpeed;
        [Tooltip("Cuánto abre el collar en reposo, de 0 a 1")]
        public float frill;
        [Tooltip("Segundos de descanso entre ataques")]
        public float pause;
        [Tooltip("Segundos de aviso antes de disparar")]
        public float warning;
        public float bulletSpeed;

        [Header("Ráfaga")]
        public int burstShots;
        public float burstInterval;

        [Header("Abanico")]
        public int fanWaves;
        public int fanBullets;

        [Header("Anillo")]
        public int ringWaves;

        [Header("Embestida")]
        [Tooltip("Embestidas seguidas")]
        public int charges;
        [Tooltip("Segundos que se ve la trayectoria marcada antes de embestir")]
        public float chargeWarning;
        public float chargeSpeed;
    }

    [Header("Piezas (las rellena BossBuilder)")]
    public SerpentBody body;
    [Tooltip("Vida del boss: está en el núcleo, el punto débil")]
    public Health core;
    public EnemyBullet bulletPrefab;
    [Tooltip("Tubo translúcido que marca por dónde pasará la embestida")]
    public Transform chargeLane;

    [Header("Recorrido en forma de ocho")]
    [Tooltip("Centro del ocho respecto a la posición del boss. Z negativa = más cerca de la nave")]
    public Vector3 orbitCenter = new Vector3(0f, 2f, -5f);
    [Tooltip("Medio ancho, medio alto y media profundidad del ocho")]
    public Vector3 orbitSize = new Vector3(15f, 5.5f, 5f);
    [Tooltip("Grados por segundo que puede girar la cabeza")]
    public float turnRate = 150f;
    public float acceleration = 35f;
    [Tooltip("Velocidad mientras apunta: casi parada, es el mejor momento para dispararle")]
    public float aimSpeed = 3f;

    [Header("Ataques")]
    [Tooltip("Grados entre los disparos del abanico. La nave tiene que caber entre dos")]
    public float fanAngle = 14f;
    public int ringBullets = 12;
    [Tooltip("Grados que se abre el anillo. La nave cabe en el centro")]
    public float ringAngle = 14f;

    [Header("Fases: la segunda empieza con la mitad de la vida")]
    public Phase calm = new Phase
    {
        pattern = new[] { Attack.Burst, Attack.Fan, Attack.Charge },
        glow = new Color(0.1f, 1.5f, 1.7f),
        swimSpeed = 9f, frill = 0.3f, pause = 1.5f, warning = 1f, bulletSpeed = 17f,
        burstShots = 5, burstInterval = 0.2f,
        fanWaves = 2, fanBullets = 5, ringWaves = 1,
        charges = 1, chargeWarning = 1.2f, chargeSpeed = 42f,
    };
    public Phase enraged = new Phase
    {
        pattern = new[] { Attack.Ring, Attack.Charge, Attack.Burst, Attack.Fan },
        glow = new Color(2.2f, 0.15f, 0.45f),
        swimSpeed = 13f, frill = 0.75f, pause = 0.9f, warning = 0.75f, bulletSpeed = 22f,
        burstShots = 8, burstInterval = 0.15f,
        fanWaves = 3, fanBullets = 7, ringWaves = 2,
        charges = 2, chargeWarning = 1f, chargeSpeed = 50f,
    };

    [Tooltip("Multiplica la vida del núcleo. Se puede cambiar por código antes de Activate, por " +
             "ejemplo si la nave llega con el láser mejorado y el combate sería demasiado corto")]
    public float healthMultiplier = 1f;

    [Header("Muerte")]
    [Tooltip("Segundos de agonía antes de la primera explosión")]
    public float agonyTime = 1.4f;
    [Tooltip("Segundos entre la explosión de un segmento y la del siguiente")]
    public float chainInterval = 0.11f;

    [Header("Efectos")]
    public GameObject plateEffect;
    public GameObject segmentEffect;
    public GameObject headEffect;

    [Header("Sonido (si un clip está vacío, no suena)")]
    public AudioSource audioSource;
    public AudioClip roarClip;
    public AudioClip warningClip;
    public AudioClip shootClip;
    public AudioClip chargeClip;
    public AudioClip coreHitClip;
    public AudioClip armorHitClip;
    public AudioClip plateBreakClip;
    public AudioClip segmentExplosionClip;
    public AudioClip headExplosionClip;

    // Lo usan GameManager y HUD. Al morir el boss apunta a un objeto destruido, que HUD
    // interpreta como vida 0.
    public Health Health => core;

    const float CarrotDistance = 6f;
    const float LaneLength = 75f;
    const float LaneLockTime = 0.3f; // fracción del aviso en la que la trayectoria queda fija

    readonly List<EnemyBullet> bullets = new List<EnemyBullet>();

    Transform player;
    PlayerHealth playerHealth;
    Phase phase;
    Vector3 origin;

    // Movimiento de la cabeza
    Vector3 heading;
    Vector3? waypoint;     // null = nadar en ocho
    float speed, targetSpeed, currentTurnRate, orbitAngle;

    bool charging;         // en plena embestida no se puede interrumpir
    bool halfLife;         // toca pasar a la segunda fase
    float nextArmorSound;

    void Awake()
    {
        origin = transform.position;
        // Hasta que empieza el combate no se ve ni se toca: aparece nadando desde detrás.
        body.gameObject.SetActive(false);
        chargeLane.gameObject.SetActive(false);
    }

    // Lo llama GameManager cuando el raíl llega a la zona del boss.
    public void Activate(Transform target)
    {
        player = target;
        playerHealth = target.GetComponent<PlayerHealth>();
        playerHealth.ShieldChanged += OnPlayerShieldChanged;
        phase = calm;

        core.maxHealth = Mathf.RoundToInt(core.maxHealth * healthMultiplier);
        body.gameObject.SetActive(true); // aquí se ejecutan los Awake de la serpiente
        body.LookTarget = player;
        body.GlowColor = phase.glow;
        core.Invulnerable = true;
        core.Damaged += OnDamaged;
        core.Died += OnDied;
        body.head.ArmorHit += OnArmorHit;
        foreach (var segment in body.segments) segment.ArmorHit += OnArmorHit;

        StartCoroutine(EntranceRoutine());
    }

    // ==================== movimiento ====================

    void Update()
    {
        if (player == null) return; // el combate no ha empezado

        // La cabeza tiene una dirección y una velocidad. En cada frame gira un poco hacia su
        // destino, con un giro máximo por segundo: por eso traza curvas y nunca esquinas.
        Vector3 destination = waypoint ?? NextOrbitPoint();
        Vector3 wanted = (destination - body.HeadPoint).normalized;
        heading = Vector3.RotateTowards(heading, wanted, currentTurnRate * Mathf.Deg2Rad * Time.deltaTime, 0f);
        speed = Mathf.MoveTowards(speed, targetSpeed, acceleration * Time.deltaTime);

        body.MoveHead(body.HeadPoint + heading * (speed * Time.deltaTime), heading);
    }

    // Truco de la zanahoria: un punto corre por el ocho siempre un poco por delante de la
    // cabeza, y ella lo persigue. Venga de donde venga, se incorpora al recorrido sin saltos.
    Vector3 NextOrbitPoint()
    {
        Vector3 point = OrbitPoint(orbitAngle);
        for (int i = 0; i < 200 && Vector3.Distance(point, body.HeadPoint) < CarrotDistance; i++)
        {
            orbitAngle += 0.03f;
            point = OrbitPoint(orbitAngle);
        }
        return point;
    }

    // Un seno en X y otro del doble de rápido en Y dibujan un ocho tumbado. La Z separa los dos
    // pasos por el centro: si no, el cuerpo se atravesaría a sí mismo.
    Vector3 OrbitPoint(float angle) => origin + orbitCenter + new Vector3(
        Mathf.Sin(angle) * orbitSize.x,
        Mathf.Sin(angle * 2f) * orbitSize.y,
        Mathf.Cos(angle) * orbitSize.z);

    void SwimInOrbit(float newSpeed)
    {
        waypoint = null;
        targetSpeed = newSpeed;
        currentTurnRate = turnRate;
    }

    // Nada hasta un punto. Termina al llegar o al pasarse de largo.
    IEnumerator SwimTo(Vector3 point, float newSpeed)
    {
        waypoint = point;
        targetSpeed = newSpeed;
        currentTurnRate = turnRate;

        bool approached = false;
        for (float t = 0f; t < 5f; t += Time.deltaTime) // tope de seguridad
        {
            // Producto escalar positivo = el punto queda por delante. Si estaba delante y ya no
            // lo está, lo hemos pasado; si nunca lo ha estado, es que aún está dando la vuelta.
            Vector3 left = point - body.HeadPoint;
            bool ahead = Vector3.Dot(left, heading) > 0f;
            approached |= ahead;
            if (left.magnitude < 4f || (approached && !ahead && left.magnitude < 12f)) yield break;
            yield return null;
        }
    }

    // Postura de reposo: nada en ocho con el cuello estirado, mirando a la nave.
    void Relax()
    {
        SwimInOrbit(phase.swimSpeed);
        body.Reach = 1f;
        body.Look = 1f;
        body.Wave = 1f;
        body.JawOpen = 0.1f;
        body.FrillOpen = phase.frill;
        body.Warning = 0f;
        chargeLane.gameObject.SetActive(false);
        charging = false;
    }

    // ==================== entrada ====================

    // Pasa por encima de la nave desde detrás, se pierde en la niebla, da la vuelta y ruge.
    // Durante la entrada no tiene colliders: ni hace daño ni se le puede herir.
    IEnumerator EntranceRoutine()
    {
        body.SetSolid(false);
        body.Lit = 0f;
        float shipZ = player.position.z;

        heading = Vector3.forward;
        speed = 30f;
        body.Place(new Vector3(origin.x + 8f, origin.y + 9.5f, shipZ - 26f), heading);
        Shake(0.15f, 2.2f);

        yield return SwimTo(new Vector3(origin.x + 4f, origin.y + 8.5f, shipZ + 22f), 30f);
        yield return SwimTo(new Vector3(origin.x - 12f, origin.y + 3f, origin.z + 12f), 30f);

        SwimInOrbit(18f);
        yield return new WaitForSeconds(1.1f);
        Relax();
        targetSpeed = aimSpeed;
        yield return new WaitForSeconds(0.5f);

        // Las luces se encienden de la cabeza a la cola mientras ruge
        Roar();
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.3f)
        {
            body.Lit = t;
            yield return null;
        }
        body.Lit = 1f;

        body.SetSolid(true);
        core.Invulnerable = false;
        yield return FightRoutine();
    }

    void Roar()
    {
        body.JawOpen = 1f;
        body.FrillOpen = 1f;
        Shake(0.5f, 1.2f);
        Play(roarClip);
    }

    // ==================== combate ====================

    IEnumerator FightRoutine()
    {
        for (int i = 0; ; i++)
        {
            Relax();
            yield return new WaitForSeconds(phase.pause);
            while (!GameManager.IsPlaying) yield return null; // la nave ha muerto: solo nada

            switch (phase.pattern[i % phase.pattern.Length])
            {
                case Attack.Burst: yield return BurstRoutine(); break;
                case Attack.Fan: yield return FanRoutine(); break;
                case Attack.Ring: yield return RingRoutine(); break;
                case Attack.Charge: yield return ChargeRoutine(); break;
            }

            // Si la media vida llegó en plena embestida, el cambio de fase esperaba aquí.
            if (halfLife && phase == calm)
            {
                yield return PhaseTwoRoutine();
                yield break;
            }
        }
    }

    // Aviso común: casi se para, abre la boca y/o el collar y las luces corren a la cabeza.
    IEnumerator WarnRoutine(float jaw, float frill)
    {
        targetSpeed = aimSpeed;
        body.JawOpen = jaw;
        body.FrillOpen = frill;
        body.Warning = 1f;
        Play(warningClip);
        yield return new WaitForSeconds(phase.warning);
        body.Warning = 0f;
    }

    // Ráfaga: disparos seguidos hacia la nave. Se esquiva sin dejar de moverse.
    IEnumerator BurstRoutine()
    {
        yield return WarnRoutine(1f, phase.frill);
        for (int i = 0; i < phase.burstShots; i++)
        {
            Shoot(AimAtPlayer());
            Play(shootClip);
            yield return new WaitForSeconds(phase.burstInterval);
        }
    }

    // Abanico: una línea de disparos que gira en cada oleada. Se esquiva saliendo de la línea
    // (arriba o abajo si es horizontal, a un lado si es vertical) o por un hueco.
    IEnumerator FanRoutine()
    {
        yield return WarnRoutine(0.3f, 1f);
        for (int wave = 0; wave < phase.fanWaves; wave++)
        {
            Quaternion line = AimAtPlayer() * Quaternion.Euler(0f, 0f, wave * 180f / phase.fanWaves);
            float first = -(phase.fanBullets - 1) / 2f;
            for (int i = 0; i < phase.fanBullets; i++)
                Shoot(line * Quaternion.Euler(0f, (first + i) * fanAngle, 0f));

            Play(shootClip);
            yield return new WaitForSeconds(0.75f);
        }
    }

    // Anillo: un círculo alrededor de la nave. Al revés que los demás: se esquiva quedándose
    // quieto en el centro, y castiga al que se mueve por inercia.
    IEnumerator RingRoutine()
    {
        yield return WarnRoutine(1f, 1f);
        for (int wave = 0; wave < phase.ringWaves; wave++)
        {
            Quaternion aim = AimAtPlayer();
            for (int i = 0; i < ringBullets; i++)
                Shoot(aim * Quaternion.Euler(0f, 0f, i * 360f / ringBullets) * Quaternion.Euler(0f, ringAngle, 0f));

            Play(shootClip);
            yield return new WaitForSeconds(0.9f);
        }
    }

    // Embestida: se aparta a un lado, marca la trayectoria y cruza en línea recta el sitio donde
    // estaba la nave. Como el cuerpo sigue el rastro de la cabeza, todo él pasa por el tubo
    // marcado: basta con salir de ahí.
    IEnumerator ChargeRoutine()
    {
        for (int i = 0; i < phase.charges; i++)
        {
            // Empieza en el lado contrario a la nave: así cruza la pantalla y se ve venir
            float side = player.position.x >= origin.x ? 1f : -1f;
            body.Reach = 0f;
            body.FrillOpen = 0f;
            yield return SwimTo(new Vector3(origin.x - side * 16f, origin.y + 5f, origin.z - 5f), 22f);

            // Aviso: un hilo fino sigue a la nave y, al poco, se queda fijo y se ensancha. Desde
            // ese momento ya no corrige el rumbo: es la señal de que hay que apartarse.
            waypoint = body.HeadPoint + heading * 50f;
            targetSpeed = 0f;
            speed = Mathf.Min(speed, 10f); // para del todo antes de que el tubo se quede fijo
            body.JawOpen = 0.6f;
            body.Wave = 0.15f;
            body.Warning = 1f;
            chargeLane.gameObject.SetActive(true);
            Play(warningClip);

            Vector3 direction = heading;
            for (float t = 0f; t < 1f; t += Time.deltaTime / phase.chargeWarning)
            {
                if (t < LaneLockTime) direction = (player.position - body.HeadPoint).normalized;
                ShowLane(direction, t);
                yield return null;
            }

            // ¡Va! Con giro 0 la cabeza mantiene el rumbo y sale exactamente por el tubo.
            charging = true;
            heading = direction;
            currentTurnRate = 0f;
            targetSpeed = phase.chargeSpeed;
            speed = phase.chargeSpeed * 0.6f;
            body.Look = 0f;
            body.JawOpen = 1f;
            // El collider del núcleo es más ancho que el tubo, para que sea fácil acertarle.
            // Sin quitarlo aquí, golpearía a quien ya ha salido de la zona marcada.
            core.GetComponent<Collider>().enabled = false;
            Shake(0.3f, 1f);
            Play(chargeClip);

            float shipZ = player.position.z;
            while (body.HeadPoint.z > shipZ - 3f) yield return null;

            // Detrás de la nave está la cámara, en el centro del raíl. Calculamos en qué X pasaría
            // por ella siguiendo recto y giramos en seco hacia ese lado, para no atravesarla.
            float crossX = body.HeadPoint.x - direction.x / direction.z * 7f;
            float exit = crossX >= origin.x ? 1f : -1f;
            waypoint = body.HeadPoint + new Vector3(exit * 40f, 0f, 0f);
            currentTurnRate = 400f;
            yield return new WaitForSeconds(0.35f);

            // Vuelve por fuera de la pantalla. El tubo se apaga cuando ya ha pasado la cola.
            body.Warning = 0f;
            body.JawOpen = 0.1f;
            yield return SwimTo(new Vector3(origin.x + exit * 40f, origin.y + 5f, shipZ + 4f), phase.chargeSpeed);
            chargeLane.gameObject.SetActive(false);
            yield return SwimTo(new Vector3(origin.x + exit * 24f, origin.y + 4f, origin.z + 6f), phase.chargeSpeed);
            body.Wave = 1f;
            body.Look = 1f;
            body.SetSolid(true);
            charging = false;
        }
    }

    // Una embestida solo golpea una vez. El cuerpo tarda más en pasar de lo que dura la
    // invulnerabilidad de la nave: sin esto, la cabeza y la cola harían daño por separado.
    void OnPlayerShieldChanged()
    {
        if (charging) body.SetSolid(false);
    }

    void ShowLane(Vector3 direction, float progress)
    {
        // InverseLerp: 0 mientras apunta y de 0 a 1 desde que se fija. Elevar la diferencia al
        // cuadrado lo hace crecer deprisa al principio, hasta el grosor real de la serpiente.
        float left = 1f - Mathf.InverseLerp(LaneLockTime, 1f, progress);
        float radius = Mathf.Lerp(2.6f, 0.25f, left * left);
        chargeLane.SetPositionAndRotation(body.HeadPoint, Quaternion.LookRotation(direction));
        chargeLane.localScale = new Vector3(radius, radius, LaneLength);
    }

    Quaternion AimAtPlayer() => Quaternion.LookRotation(player.position - body.mouth.position);

    void Shoot(Quaternion direction)
    {
        EnemyBullet bullet = Instantiate(bulletPrefab, body.mouth.position, direction);
        bullet.speed = phase.bulletSpeed;

        // Las guardamos para poder borrarlas si el boss muere. Las que ya no existen, fuera.
        bullets.RemoveAll(b => b == null);
        bullets.Add(bullet);
    }

    // ==================== daño y fases ====================

    // Una bomba puede tocar muchos segmentos a la vez: con un sonido basta.
    void OnArmorHit()
    {
        if (Time.time < nextArmorSound) return;
        nextArmorSound = Time.time + 0.08f;
        Play(armorHitClip);
    }

    void OnDamaged()
    {
        Play(coreHitClip);
        if (halfLife || core.Current > core.maxHealth / 2 || core.Current == 0) return;

        halfLife = true;
        // Si se interrumpiera una embestida, la serpiente giraría encima de la nave sin avisar.
        // En ese caso espera a que acabe (lo comprueba FightRoutine).
        if (charging) return;
        StopAllCoroutines();
        StartCoroutine(PhaseTwoRoutine());
    }

    // Pierde la coraza del lomo, segmento a segmento, y sus luces cambian de color.
    IEnumerator PhaseTwoRoutine()
    {
        core.Invulnerable = true;
        phase = enraged;
        Relax();
        targetSpeed = aimSpeed;
        yield return new WaitForSeconds(0.4f);

        Roar();
        Play(plateBreakClip);
        body.head.BreakPlate(plateEffect);
        for (int i = 0; i < body.segments.Length; i++)
        {
            body.segments[i].BreakPlate(plateEffect);
            body.GlowColor = Color.Lerp(calm.glow, enraged.glow, (i + 1f) / body.segments.Length);
            yield return new WaitForSeconds(0.07f);
        }
        yield return new WaitForSeconds(0.4f);

        core.Invulnerable = false;
        yield return FightRoutine();
    }

    // ==================== muerte ====================

    // Health avisa aquí y justo después destruye el núcleo. Solo ocurre una vez.
    void OnDied()
    {
        StopAllCoroutines();
        StartCoroutine(DeathRoutine());
    }

    IEnumerator DeathRoutine()
    {
        // Ya ha ganado: nada puede matar a la nave mientras mira la explosión.
        float length = agonyTime + chainInterval * body.segments.Length + 7f;
        playerHealth.AddInvulnerability(length);
        body.SetSolid(false);
        foreach (var bullet in bullets)
            if (bullet != null) bullet.GetComponent<ContactDamage>().OnHitPlayer(); // estalla sin dañar

        // 1. Agonía: se retuerce y le fallan las luces
        Relax();
        body.waveAmplitude *= 2f;
        body.Flicker = 1f;
        body.Look = 0.4f;
        Roar();

        // Si muere en plena embestida puede estar fuera de la pantalla: antes vuelve al centro
        Vector3 center = origin + orbitCenter;
        if (Vector3.Distance(body.HeadPoint, center) > 22f) yield return SwimTo(center, 35f);

        SwimInOrbit(5f);
        yield return new WaitForSeconds(agonyTime);

        // 2. Cadena de la cola a la cabeza: la mirada acaba donde está la explosión grande
        for (int i = body.segments.Length - 1; i >= 0; i--)
        {
            body.segments[i].Explode(segmentEffect);
            Shake(0.25f, 0.3f);
            Play(segmentExplosionClip);
            yield return new WaitForSeconds(chainInterval);
        }

        // 3. La cabeza y, cuando ya se ha visto, la victoria
        yield return new WaitForSeconds(0.25f);
        targetSpeed = speed = 0f;
        body.head.Explode(headEffect);
        Shake(1f, 0.8f);
        Play(headExplosionClip);
        yield return new WaitForSeconds(0.7f);
        GameManager.Instance.Win();
    }

    // ==================== utilidades ====================

    static void Shake(float strength, float duration) => CameraShake.Shake(strength, duration);

    void Play(AudioClip clip)
    {
        if (clip != null) audioSource.PlayOneShot(clip);
    }
}
