using UnityEngine;

// Obstáculo 2: fumarola del fondo que lanza un chorro de lava intermitente.
// Repite siempre el mismo ciclo: calma → aviso (la boca brilla y burbujea) → chorro.
// El collider del chorro solo está encendido mientras se ve la lava.
[RequireComponent(typeof(ContactDamage))]
public class ObstacleLavaVent : MonoBehaviour
{
    enum Phase { Calm, Warning, Eruption }

    [Tooltip("Distancia en Z a la nave a partir de la cual empieza el ciclo")]
    public float activationDistance = 50f;

    [Header("Ciclo (segundos)")]
    public float calmTime = 1f;
    public float warningTime = 1f;
    public float eruptionTime = 1.5f;

    [Tooltip("Segundos que lleva adelantado el ciclo al activarse. Con los valores por defecto, al " +
             "pasar la nave: 1 = hay chorro, 2.75 = está en calma. Sirve para alternar varias fumarolas")]
    public float startOffset = 1f;

    [Header("Chorro")]
    [Tooltip("Vacío en la boca. El chorro cuelga de él y crece escalando en Y (1 = altura completa)")]
    public Transform column;
    [Tooltip("Segundos que tarda el chorro en subir, y también en apagarse")]
    public float growTime = 0.2f;

    [Header("Aviso")]
    public Renderer mouth;
    public Material calmMaterial;
    public Material warningMaterial;
    public ParticleSystem bubbles;
    public ParticleSystem embers;

    [Header("Sonido (opcional)")]
    public AudioClip warningSound;
    public AudioClip eruptionSound;

    Phase current;
    bool active;
    float time;
    Vector3 mouthScale;

    void Start()
    {
        mouthScale = mouth.transform.localScale;
        SetColumn(0f);
    }

    void Update()
    {
        if (!PlayerTracker.TryGet(out Transform ship)) return;
        float ahead = transform.position.z - ship.position.z;

        if (!active)
        {
            if (ahead > activationDistance || ahead < 0f) return;
            active = true;
            time = startOffset;
        }
        else if (ahead < -15f)
        {
            // Ya queda detrás de la cámara: paramos el script y sus partículas.
            Enter(Phase.Calm);
            SetColumn(0f);
            enabled = false;
            return;
        }

        time += Time.deltaTime;

        // Repeat es el resto de la división: el tiempo vuelve a 0 al acabar cada ciclo.
        float t = Mathf.Repeat(time, calmTime + warningTime + eruptionTime);

        if (t < calmTime)
        {
            Enter(Phase.Calm);
            SetColumn(0f);
        }
        else if (t < calmTime + warningTime)
        {
            Enter(Phase.Warning);
            // La boca late cada vez más grande.
            float progress = (t - calmTime) / warningTime;
            mouth.transform.localScale = mouthScale * (1f + progress * (0.35f + 0.2f * Mathf.Sin(t * 25f)));
        }
        else
        {
            Enter(Phase.Eruption);
            float elapsed = t - calmTime - warningTime;
            float left = eruptionTime - elapsed;
            // Sube al principio y baja al final: manda el menor de los dos.
            SetColumn(Mathf.Clamp01(Mathf.Min(elapsed, left) / growTime));
        }
    }

    // Lo que solo hay que hacer una vez, al cambiar de fase.
    void Enter(Phase next)
    {
        if (next == current) return;
        current = next;

        mouth.sharedMaterial = next == Phase.Calm ? calmMaterial : warningMaterial;
        mouth.transform.localScale = mouthScale;
        Toggle(bubbles, next == Phase.Warning);
        Toggle(embers, next == Phase.Eruption);

        if (next == Phase.Warning) OneShotSound.Play(warningSound);
        if (next == Phase.Eruption) OneShotSound.Play(eruptionSound);
    }

    // Stop deja de emitir, pero las partículas que ya han salido terminan su vida.
    static void Toggle(ParticleSystem particles, bool on)
    {
        if (on) particles.Play();
        else particles.Stop();
    }

    // height: 0 = apagado, 1 = altura completa. El collider cuelga de 'column', así que
    // crece con ella y se apaga al desactivarla: nunca hace daño algo que no se ve.
    void SetColumn(float height)
    {
        column.gameObject.SetActive(height > 0f);
        if (height <= 0f) return;

        // El grosor tiembla un poco para que parezca un líquido y no un poste.
        float wobble = 1f + Mathf.Sin(Time.time * 30f) * 0.06f;
        column.localScale = new Vector3(wobble, height, wobble);
    }
}
