using UnityEngine;

// Obstáculo 1: tentáculo gigante que sale del fondo y barre el raíl de lado a lado.
// No se puede destruir: hay que pasar por el lado contrario.
// Se anima sin rig: es una cadena de objetos, cada uno hijo del anterior. Al girar uno,
// giran con él todos los que cuelgan, y así se dobla el tentáculo entero.
[RequireComponent(typeof(ContactDamage))]
public class ObstacleTentacle : MonoBehaviour
{
    [Tooltip("Distancia en Z a la que sale del fondo al acercarse la nave")]
    public float activationDistance = 50f;

    [Tooltip("Segundos que tarda en salir del todo")]
    public float riseTime = 1.2f;

    [Header("Barrido")]
    [Tooltip("Ángulo máximo a cada lado")]
    public float sweepAngle = 42f;

    [Tooltip("Segundos de una ida y vuelta completa")]
    public float period = 4f;

    [Tooltip("En qué punto del barrido empieza, en grados. Con los valores por defecto, al pasar la " +
             "nave está: 90 = en el centro, 0 = a la derecha, 180 = a la izquierda")]
    public float phase = 90f;

    [Header("Visual")]
    [Tooltip("Vacío del que cuelga la cadena: es el que sube desde el fondo")]
    public Transform root;
    [Tooltip("Todos los eslabones, de la base a la punta")]
    public Transform[] joints;
    [Tooltip("Cuánto se hunde mientras está escondido")]
    public float hiddenDepth = 18f;
    public GameObject riseEffect;

    [Header("Sonido (opcional)")]
    public AudioClip riseSound;

    bool active;
    float time;

    void Start() => Pose(0f);

    void Update()
    {
        if (!active)
        {
            if (!PlayerTracker.TryGet(out Transform ship)) return;
            float ahead = transform.position.z - ship.position.z;
            if (ahead > activationDistance || ahead < 0f) return;

            active = true;
            // El padre de la cadena está en el suelo, que es por donde sale el tentáculo.
            if (riseEffect != null) Instantiate(riseEffect, root.parent.position, Quaternion.identity);
            OneShotSound.Play(riseSound);
        }

        // El tiempo cuenta desde que se activa, y eso siempre pasa a la misma distancia:
        // por eso el barrido coincide igual en cada partida.
        time += Time.deltaTime;
        Pose(Mathf.SmoothStep(0f, 1f, time / riseTime));
    }

    // rise: 0 = escondido bajo el fondo, 1 = fuera del todo
    void Pose(float rise)
    {
        root.localPosition = Vector3.down * (hiddenDepth * (1f - rise));

        float cycle = (time / period * 360f + phase) * Mathf.Deg2Rad;
        for (int i = 0; i < joints.Length; i++)
        {
            // La base hace medio giro y el resto se reparte entre los demás eslabones.
            // El retraso (i * 0.12) hace que la punta llegue más tarde, como un látigo.
            float share = i == 0 ? 0.5f : 0.5f / (joints.Length - 1);
            float angle = Mathf.Sin(cycle - i * 0.12f) * sweepAngle * share;
            // Signo negativo: rotar en Z positivo inclina hacia la izquierda.
            joints[i].localRotation = Quaternion.Euler(0f, 0f, -angle);
        }
    }
}
