using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Cambia de escena con un fundido a negro. Uso: ScreenFader.Load(SceneNames.Menu)
// Se crea solo la primera vez y sobrevive a los cambios de escena.
public class ScreenFader : MonoBehaviour
{
    const float FadeTime = 0.5f;

    static ScreenFader instance;

    Image black;
    bool busy;

    public static void Load(string sceneName)
    {
        if (instance == null) instance = Create();
        if (!instance.busy) instance.StartCoroutine(instance.LoadRoutine(sceneName));
    }

    static ScreenFader Create()
    {
        var go = new GameObject("ScreenFader");
        DontDestroyOnLoad(go);

        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000; // por encima de cualquier otra interfaz
        go.AddComponent<GraphicRaycaster>(); // durante el fundido no se puede pulsar ningún botón

        var fader = go.AddComponent<ScreenFader>();
        fader.black = go.AddComponent<Image>();
        fader.SetAlpha(0f);
        return fader;
    }

    IEnumerator LoadRoutine(string sceneName)
    {
        busy = true;
        yield return Fade(0f, 1f);

        Time.timeScale = 1f; // por si veníamos de la pausa
        yield return SceneManager.LoadSceneAsync(sceneName);

        yield return Fade(1f, 0f);
        busy = false;
    }

    IEnumerator Fade(float from, float to)
    {
        // unscaledDeltaTime sigue contando aunque el juego esté en pausa (timeScale = 0)
        // El tope evita que el primer frame tras cargar, que es muy largo, se salte el fundido.
        for (float t = 0f; t < FadeTime; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
        {
            SetAlpha(Mathf.Lerp(from, to, t / FadeTime));
            yield return null;
        }
        SetAlpha(to);
    }

    void SetAlpha(float alpha)
    {
        black.color = new Color(0f, 0.02f, 0.05f, alpha);
        black.raycastTarget = alpha > 0f;
    }
}
