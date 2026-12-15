using UnityEngine;

// Animación de la serpiente, sin rig ni Animator: todo se calcula por código.
//
// Idea principal: el RASTRO. La cabeza va dejando migas de pan cada medio metro y cada segmento
// se coloca sobre ese rastro, a una distancia fija de la cabeza (el primero a 2,3 unidades, el
// segundo a 4,6...). Así cada uno pasa exactamente por donde pasó el anterior, como una
// serpiente de verdad, y para curvar el cuerpo basta con girar la cabeza.
//
// Encima del rastro se suman dos desplazamientos:
//   - la ondulación: un seno que recorre el cuerpo y crece hacia la cola
//   - el cuello: los primeros segmentos se estiran hacia la nave, como una cobra
//
// Boss decide adónde va la cabeza (MoveHead) y qué postura pone; este script solo la dibuja.
public class SerpentBody : MonoBehaviour
{
    [Header("Piezas (las rellena BossBuilder)")]
    public SerpentSegment head;
    public Transform jaw;
    public Transform mouth;
    public Transform core;
    [Tooltip("Espinas del collar que se abre alrededor de la cabeza")]
    public Transform[] frill;
    [Tooltip("Segmentos, del cuello a la cola")]
    public SerpentSegment[] segments;

    [Header("Cuerpo")]
    [Tooltip("Distancia entre un segmento y el siguiente, medida sobre el rastro")]
    public float spacing = 2.3f;
    [Tooltip("Cuánto se adelanta la cabeza hacia la nave cuando estira el cuello")]
    public float neckLength = 8.5f;
    [Tooltip("Cuántos segmentos forman el cuello")]
    public int neckSegments = 7;

    [Header("Ondulación")]
    [Tooltip("Desplazamiento lateral de la cola. En la cabeza es 0")]
    public float waveAmplitude = 1.3f;
    [Tooltip("Velocidad de la onda")]
    public float waveSpeed = 3.2f;
    [Tooltip("Desfase entre segmentos: cuanto mayor, más curvas caben en el cuerpo")]
    public float wavePhase = 0.55f;

    [Header("Luces")]
    [ColorUsage(false, true)] public Color warningColor = new Color(1.7f, 1.35f, 0.3f);

    // Postura que pide Boss. Son objetivos: en cada frame nos acercamos a ellos poco a poco, así
    // Boss puede cambiarlos de golpe sin que la serpiente dé saltos.
    public Transform LookTarget { get; set; }
    public float Reach { get; set; }        // 0 = cuello recogido, 1 = estirado hacia la nave
    public float Look { get; set; }         // 0 = mira hacia donde nada, 1 = mira a la nave
    public float JawOpen { get; set; }
    public float FrillOpen { get; set; }
    public float Warning { get; set; }      // 1 = las luces corren hacia la cabeza: va a atacar
    public float Wave { get; set; } = 1f;   // 0 = cuerpo recto
    public float Lit { get; set; } = 1f;    // fracción del cuerpo con las luces encendidas
    public float Flicker { get; set; }      // 1 = las luces fallan (muerte)
    public Color GlowColor { get; set; } = Color.cyan;

    public Vector3 HeadPoint { get; private set; }

    const float TrailStep = 0.5f;   // distancia entre migas
    const float JawAngle = 38f;
    const float FrillClosed = 68f;  // grados de inclinación hacia atrás
    const float FrillOpened = 12f;

    Vector3[] trail;      // buffer circular: al llenarse, las migas nuevas pisan las más viejas
    int newest;
    Vector3[] positions;  // posición final de cada pieza; la 0 es la cabeza
    Quaternion[] frillBase;
    Vector3 coreScale;
    Vector3 heading = Vector3.forward;
    float reach, look, jawOpen, frillOpen, warning, wave = 1f, time;

    void Awake()
    {
        positions = new Vector3[segments.Length + 1];
        // Unas cuantas migas de más para que la cola nunca se quede sin rastro
        trail = new Vector3[Mathf.CeilToInt((positions.Length + 1) * spacing / TrailStep) + 4];

        frillBase = new Quaternion[frill.Length];
        for (int i = 0; i < frill.Length; i++) frillBase[i] = frill[i].localRotation;
        coreScale = core.localScale;
    }

    // Coloca la serpiente de golpe, estirada en línea recta detrás de la cabeza.
    public void Place(Vector3 position, Vector3 direction)
    {
        HeadPoint = position;
        heading = direction.normalized;
        newest = trail.Length - 1;
        for (int i = 0; i < trail.Length; i++)
            trail[newest - i] = position - heading * (TrailStep * i);
    }

    public void MoveHead(Vector3 position, Vector3 direction)
    {
        HeadPoint = position;
        heading = direction;

        // Dejamos migas hasta alcanzar a la cabeza. Es un while porque en un frame largo puede
        // avanzar más de un paso, y las migas deben quedar siempre a la misma distancia.
        while (Vector3.Distance(trail[newest], position) >= TrailStep)
        {
            Vector3 crumb = Vector3.MoveTowards(trail[newest], position, TrailStep);
            newest = (newest + 1) % trail.Length;
            trail[newest] = crumb;
        }
    }

    // Punto del rastro que queda a 'distance' unidades por detrás de la cabeza.
    Vector3 PointBehind(float distance)
    {
        float toNewest = Vector3.Distance(HeadPoint, trail[newest]);
        if (distance <= toNewest) return Vector3.MoveTowards(HeadPoint, trail[newest], distance);

        // Como las migas están a distancias iguales, sabemos entre qué dos cae sin buscar.
        float steps = (distance - toNewest) / TrailStep;
        int whole = (int)steps;
        return Vector3.Lerp(Crumb(whole), Crumb(whole + 1), steps - whole);
    }

    // Miga número 'age' contando desde la más reciente.
    Vector3 Crumb(int age) => trail[(newest - age + trail.Length) % trail.Length];

    // LateUpdate: primero Boss mueve la cabeza (Update), después colocamos el cuerpo.
    void LateUpdate()
    {
        time += Time.deltaTime;
        reach = Approach(reach, Reach, 3f);
        look = Approach(look, Look, 4f);
        jawOpen = Approach(jawOpen, JawOpen, 9f);
        frillOpen = Approach(frillOpen, FrillOpen, 6f);
        warning = Approach(warning, Warning, 8f);
        wave = Approach(wave, Wave, 4f);

        PlacePieces();
        PoseHead();
        UpdateLights();
    }

    // Acercamiento suave que da el mismo resultado a cualquier número de FPS.
    static float Approach(float current, float target, float rate) =>
        Mathf.Lerp(current, target, 1f - Mathf.Exp(-rate * Time.deltaTime));

    void PlacePieces()
    {
        Vector3 toTarget = LookTarget != null ? (LookTarget.position - HeadPoint).normalized : heading;

        // 1. Posiciones
        for (int i = 0; i < positions.Length; i++)
        {
            Vector3 point = PointBehind(i * spacing);

            // La onda va de lado respecto a la dirección del cuerpo en ese punto. Restar la fase
            // hace que viaje hacia la cola, que es lo que parece empujar a la serpiente.
            Vector3 along = point - PointBehind((i + 1) * spacing);
            Vector3 side = Vector3.Cross(Vector3.up, along).normalized;
            float growth = (float)i / segments.Length;
            point += side * (Mathf.Sin(time * waveSpeed - i * wavePhase) * waveAmplitude * growth * wave);

            // El cuello: máximo en la cabeza y 0 a partir de 'neckSegments'
            float neck = Mathf.SmoothStep(1f, 0f, (float)i / neckSegments);
            positions[i] = point + toTarget * (neckLength * neck * reach);
        }

        // 2. Rotaciones: cada segmento mira del que tiene detrás al que tiene delante.
        //    Usar los dos, y no solo uno, hace que el giro sea más suave.
        for (int i = 0; i < segments.Length; i++)
        {
            Vector3 forward = positions[i] - positions[Mathf.Min(i + 2, positions.Length - 1)];
            segments[i].transform.SetPositionAndRotation(positions[i + 1], SafeLook(forward, segments[i].transform));
        }

        Quaternion swim = SafeLook(heading, head.transform);
        Quaternion stare = LookTarget != null ? SafeLook(LookTarget.position - positions[0], head.transform) : swim;
        head.transform.SetPositionAndRotation(positions[0], Quaternion.Slerp(swim, stare, look));
    }

    // LookRotation da un error si el vector es casi cero; en ese caso, se queda como estaba.
    static Quaternion SafeLook(Vector3 forward, Transform current) =>
        forward.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(forward) : current.rotation;

    void PoseHead()
    {
        // Al avisar, la mandíbula tiembla
        float tremble = Mathf.Sin(time * 45f) * 0.06f * warning;
        jaw.localRotation = Quaternion.Euler((jawOpen + tremble) * JawAngle, 0f, 0f);

        float lean = Mathf.Lerp(FrillClosed, FrillOpened, frillOpen) + Mathf.Sin(time * 2f) * 4f;
        for (int i = 0; i < frill.Length; i++)
            frill[i].localRotation = frillBase[i] * Quaternion.Euler(-lean, 0f, 0f);

        // El núcleo late para llamar la atención. Al morir el boss, Health lo destruye.
        if (core != null)
            core.localScale = coreScale * (1f + 0.12f * Mathf.Sin(time * 6f));
    }

    void UpdateLights()
    {
        head.SetGlow(LightOf(0));
        for (int i = 0; i < segments.Length; i++) segments[i].SetGlow(LightOf(i + 1));
    }

    // Color de las luces de una pieza según lo cerca que esté de la cabeza.
    Color LightOf(int index)
    {
        // Normal: un pulso tranquilo que baja hacia la cola. Elevar al cubo deja los picos
        // estrechos: se ven puntos de luz que corren, no todo el cuerpo parpadeando.
        float calm = 0.45f + 0.9f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(time * 4f - index * 0.6f), 3f);
        // Aviso: con el signo + la onda va al revés. La energía corre hacia la cabeza.
        float rush = 0.3f + 1.2f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(time * 16f + index * 0.8f), 2f);

        Color color = Color.Lerp(GlowColor * calm, warningColor * rush, warning);

        if (index >= Lit * positions.Length) color *= 0.12f;
        // Ruido en vez de azar puro: el fallo dura varios frames y parece un cortocircuito
        if (Flicker > 0f && Mathf.PerlinNoise(time * 14f, index * 0.7f) < 0.5f * Flicker) color *= 0.05f;
        return color;
    }

    public void SetSolid(bool solid)
    {
        head.SetSolid(solid);
        foreach (var segment in segments) segment.SetSolid(solid);
    }
}
