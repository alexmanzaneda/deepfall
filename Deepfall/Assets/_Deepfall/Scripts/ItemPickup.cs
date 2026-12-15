using System.Collections;
using UnityEngine;

public enum ItemType { SupplyRing, LaserUpgrade, ExtraBomb }

// Ítem que recoge la nave. Los tres comparten movimiento y animación; solo cambia Apply().
// Su collider es un trigger: los láseres lo atraviesan (LaserBolt ignora los triggers).
public class ItemPickup : MonoBehaviour
{
    public ItemType type;

    [Tooltip("Escudo que recupera el Supply Ring")]
    public int shieldAmount = 35;

    [Header("Movimiento")]
    [Tooltip("Distancia en Z a la nave a partir de la cual se mueve (si se coloca a mano en el nivel)")]
    public float activationDistance = 50f;

    [Tooltip("Velocidad a la que se acerca a la nave. Menos que el raíl (10) = más tiempo para cogerlo")]
    public float approachSpeed = 7f;

    [Tooltip("Zona a la que llega la nave. Un ítem que nace fuera se desliza hacia dentro")]
    public Vector2 reachableArea = new Vector2(7f, 3.5f);

    [Header("Imán")]
    [Tooltip("Si la nave pasa a menos de esta distancia en X/Y, el ítem va hacia ella")]
    public float magnetRadius = 4.5f;
    [Tooltip("Distancia en Z a la que empieza a funcionar el imán")]
    public float magnetDistance = 14f;
    public float magnetSpeed = 14f;

    [Header("Visual")]
    [Tooltip("Hijo con la parte visual: gira, flota y cambia de tamaño sin mover el collider")]
    public Transform visual;
    public GameObject pickupEffect;

    [Header("Sonido (opcional)")]
    public AudioClip pickupSound;

    const float PopTime = 0.35f;
    const float CollectTime = 0.3f;

    bool collected;
    float age;

    void Start() => visual.localScale = Vector3.zero; // crece en Update

    void Update()
    {
        if (collected) return; // a partir de aquí manda la corrutina

        age += Time.deltaTime;
        visual.localRotation = Quaternion.Euler(0f, age * 110f, 0f);
        visual.localPosition = Vector3.up * (Mathf.Sin(age * 3f) * 0.2f);
        visual.localScale = Vector3.one * PopScale(age / PopTime);

        if (PlayerTracker.TryGet(out Transform ship)) Move(ship);
    }

    // Aparece creciendo de 0 a 1 y pasándose un poco por el camino, como una burbuja al hincharse.
    static float PopScale(float t)
    {
        if (t >= 1f) return 1f;
        return t + Mathf.Sin(t * Mathf.PI) * 0.4f;
    }

    void Move(Transform ship)
    {
        Vector3 pos = transform.position;
        float ahead = pos.z - ship.position.z; // positivo = delante de la nave
        if (ahead > activationDistance) return;

        // La cámara está 10 unidades detrás de la nave: si se ha quedado más atrás, ya no se ve.
        if (ahead < -15f)
        {
            Destroy(gameObject);
            return;
        }

        // Le sumamos la velocidad del raíl para que se acerque siempre al mismo ritmo,
        // también cuando el raíl está parado.
        pos.z += (PlayerTracker.RailSpeed - approachSpeed) * Time.deltaTime;

        Vector2 side = pos;
        Vector2 target = new Vector2(
            Mathf.Clamp(side.x, -reachableArea.x, reachableArea.x),
            Mathf.Clamp(side.y, -reachableArea.y, reachableArea.y));
        float speed = 5f;

        bool nearInZ = Mathf.Abs(ahead) < magnetDistance;
        if (nearInZ && Vector2.Distance(side, ship.position) < magnetRadius)
        {
            target = ship.position;
            speed = magnetSpeed;
        }

        side = Vector2.MoveTowards(side, target, speed * Time.deltaTime);
        transform.position = new Vector3(side.x, side.y, pos.z);
    }

    void OnTriggerEnter(Collider other)
    {
        if (collected || !GameManager.IsPlaying) return;
        var player = other.GetComponentInParent<PlayerHealth>();
        if (player == null) return; // no es la nave

        collected = true;
        Apply(player);

        // El efecto cuelga de la nave para avanzar con ella; si no, se quedaría atrás enseguida.
        if (pickupEffect != null)
            Instantiate(pickupEffect, player.transform.position, Quaternion.identity, player.transform);
        OneShotSound.Play(pickupSound);
        StartCoroutine(CollectRoutine(player.transform));
    }

    void Apply(PlayerHealth player)
    {
        HUD hud = GameManager.Instance.hud;
        switch (type)
        {
            case ItemType.SupplyRing:
                player.Heal(shieldAmount);
                hud.ShowMessage("ESCUDO RECUPERADO", 1f);
                break;

            case ItemType.LaserUpgrade:
                bool isMax = GameSession.LaserLevel >= GameSession.MaxLaserLevel;
                if (!isMax) GameSession.LaserLevel++;
                hud.ShowMessage(isMax ? "LÁSER AL MÁXIMO" : "LÁSER NIVEL " + GameSession.LaserLevel, 1f);
                break;

            case ItemType.ExtraBomb:
                GameSession.Bombs++;
                hud.Refresh();
                hud.ShowMessage("+1 BOMBA", 1f);
                break;
        }
    }

    // La nave lo absorbe: va hacia ella mientras gira deprisa y encoge.
    IEnumerator CollectRoutine(Transform ship)
    {
        Vector3 offset = transform.position - ship.position;
        Vector3 scale = visual.localScale;

        for (float t = 0f; t < CollectTime; t += Time.deltaTime)
        {
            float left = 1f - t / CollectTime; // de 1 a 0
            transform.position = ship.position + offset * left;
            visual.localScale = scale * left;
            visual.Rotate(0f, 1080f * Time.deltaTime, 0f);
            yield return null;
        }
        Destroy(gameObject);
    }
}
