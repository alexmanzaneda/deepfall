using UnityEngine;

// Datos de la partida que deben sobrevivir al recargar la escena.
// Al morir se recarga el nivel entero (así enemigos y obstáculos vuelven a su sitio),
// y todo lo que hay en la escena se pierde. Lo estático no pertenece a ninguna escena.
public static class GameSession
{
    public const int StartLives = 3;
    public const int StartBombs = 3;

    public static int Lives { get; set; }
    public static int Bombs { get; set; }

    // Desde dónde empieza el raíl: 0 = inicio, 1 y 2 = checkpoints, 3 = boss
    public static int StartPoint { get; set; }

    // Este proyecto no reinicia lo estático al dar a Play (es más rápido), así que lo hacemos
    // nosotros. Si no, la segunda vez que diéramos a Play seguiríamos con las vidas de antes.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void NewGame()
    {
        Lives = StartLives;
        Bombs = StartBombs;
        StartPoint = 0;
    }
}
