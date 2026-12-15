using UnityEngine;

// Boss PROVISIONAL: se mueve en bucle delante de la nave y dispara ráfagas hacia ella.
// Con menos de la mitad de la vida dispara en abanico. Al morir, el jugador gana.
[RequireComponent(typeof(Health))]
public class Boss : MonoBehaviour
{
    public EnemyBullet bulletPrefab;

    [Tooltip("Segundos entre ataques")]
    public float attackInterval = 1.4f;

    [Tooltip("Cuánto se mueve en X e Y alrededor de su posición inicial")]
    public Vector2 amplitude = new Vector2(6f, 2.5f);

    [Tooltip("Separación en grados entre los disparos del abanico")]
    public float fanAngle = 14f;

    public Health Health { get; private set; }

    Transform player;
    Vector3 origin;
    float activeTime;
    float nextAttack;
    bool active;

    void Awake()
    {
        Health = GetComponent<Health>();
        origin = transform.position;
    }

    void Start()
    {
        Health.Invulnerable = !active; // no se le puede herir antes del combate
        Health.Died += OnDied;
    }

    // Lo llama GameManager cuando el raíl llega a la zona del boss.
    public void Activate(Transform target)
    {
        player = target;
        active = true;
        Health.Invulnerable = false;
        nextAttack = attackInterval;
    }

    void Update()
    {
        if (!active) return;

        activeTime += Time.deltaTime;
        transform.position = origin + new Vector3(
            Mathf.Sin(activeTime * 0.7f) * amplitude.x,
            Mathf.Sin(activeTime * 1.1f) * amplitude.y, 0f);

        if (activeTime >= nextAttack && GameManager.IsPlaying)
        {
            nextAttack = activeTime + attackInterval;
            Attack();
        }
    }

    void Attack()
    {
        Quaternion aim = Quaternion.LookRotation(player.position - transform.position);
        bool enraged = Health.Current <= Health.maxHealth / 2;
        int side = enraged ? 1 : 0;

        for (int i = -side; i <= side; i++)
            Instantiate(bulletPrefab, transform.position, aim * Quaternion.Euler(0f, i * fanAngle, 0f));
    }

    void OnDied() => GameManager.Instance.Win();
}
