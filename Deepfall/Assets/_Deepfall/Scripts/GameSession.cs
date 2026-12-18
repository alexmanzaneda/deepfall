using UnityEngine;

// Datos de la partida que deben sobrevivir al recargar la escena.
// Al morir se recarga el nivel entero (así enemigos y obstáculos vuelven a su sitio),
// y todo lo que hay en la escena se pierde. Lo estático no pertenece a ninguna escena.
public static class GameSession
{
    public const int StartLives = 3;
    public const int StartBombs = 3;
    public const int MaxLaserLevel = 3;

    public static int Lives { get; set; }
    public static int Bombs { get; set; }

    // 1 = láser normal. Lo sube el ítem Laser upgrade y ShipLaser lo usa para disparar.
    public static int LaserLevel { get; set; }

    // Desde dónde empieza el raíl: 0 = inicio, 1 y 2 = checkpoints, 3 = boss
    public static int StartPoint { get; set; }

    // Enemigos abatidos. Al morir vuelve al valor del último checkpoint: los enemigos reaparecen
    // al recargar el nivel y, si no, se podrían contar dos veces.
    public static int Hits { get; set; }
    static int hitsAtCheckpoint;

    // Este proyecto no reinicia lo estático al dar a Play (es más rápido), así que lo hacemos
    // nosotros. Si no, la segunda vez que diéramos a Play seguiríamos con las vidas de antes.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void NewGame()
    {
        Lives = StartLives;
        Bombs = StartBombs;
        LaserLevel = 1;
        StartPoint = 0;
        Hits = 0;
        hitsAtCheckpoint = 0;
    }

    // Se llama al pasar un checkpoint: los hits de hasta aquí ya no se pierden.
    public static void SaveHits() => hitsAtCheckpoint = Hits;

    // Se pierde una vida y también la mejora del láser. Las bombas se rellenan hasta las iniciales:
    // quien las ha gastado no reaparece sin ninguna, y quien lleva de más las conserva.
    public static void LoseLife()
    {
        Lives--;
        LaserLevel = 1;
        Bombs = Mathf.Max(Bombs, StartBombs);
        Hits = hitsAtCheckpoint;
    }
}
