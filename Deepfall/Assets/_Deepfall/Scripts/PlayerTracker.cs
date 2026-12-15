using UnityEngine;

// Preguntas sobre la nave que se hacen enemigos, ítems y obstáculos: dónde está y a qué
// velocidad avanza. Así los prefabs no necesitan que nadie les arrastre la nave en el Inspector
// (un prefab no puede guardar referencias a objetos de una escena).
public static class PlayerTracker
{
    // Devuelve false si todavía no hay partida (por ejemplo, en una escena de pruebas vacía).
    public static bool TryGet(out Transform ship)
    {
        var manager = GameManager.Instance;
        ship = manager != null && manager.player != null ? manager.player.transform : null;
        return ship != null;
    }

    // Unidades por segundo que avanza la nave en Z. Es 0 con el raíl parado (boss o muerte).
    public static float RailSpeed
    {
        get
        {
            var manager = GameManager.Instance;
            if (manager == null || manager.rail == null || !manager.rail.enabled) return 0f;
            return manager.rail.speed;
        }
    }
}
