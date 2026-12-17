using UnityEngine;
using UnityEngine.InputSystem;

// Lanza bombas con el clic derecho, hacia donde apunta el ratón. Cada una gasta GameSession.Bombs.
[RequireComponent(typeof(ShipAim))]
public class ShipBombs : MonoBehaviour
{
    public Bomb bombPrefab;

    [Tooltip("Segundos mínimos entre dos bombas")]
    public float cooldown = 0.6f;

    [Tooltip("Distancia del centro de la nave a la que aparece la bomba")]
    public float muzzleDistance = 2f;

    ShipAim aim;
    float nextBombTime;

    void Awake() => aim = GetComponent<ShipAim>();

    void Update()
    {
        if (!GameManager.IsPlaying || Mouse.current == null) return;

        // wasPressedThisFrame: una bomba por clic. Son pocas y no deben gastarse en ráfaga.
        if (Mouse.current.rightButton.wasPressedThisFrame && Time.time >= nextBombTime)
        {
            nextBombTime = Time.time + cooldown;
            TryLaunch();
        }
    }

    void TryLaunch()
    {
        HUD hud = GameManager.Instance.hud;
        if (GameSession.Bombs <= 0)
        {
            hud.ShowMessage("OUT OF BOMBS", 0.8f);
            Sfx.Play(Sfx.Bank.bombEmpty);
            return;
        }

        GameSession.Bombs--;
        hud.Refresh();

        Vector3 direction = (aim.FindTarget() - transform.position).normalized;
        // Sin padre, como el láser: la bomba vive en el mundo y no copia el movimiento de la nave.
        Instantiate(bombPrefab, transform.position + direction * muzzleDistance, Quaternion.LookRotation(direction));
        Sfx.Play(Sfx.Bank.bombLaunch);
    }
}
