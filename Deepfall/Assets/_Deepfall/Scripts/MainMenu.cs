using UnityEngine;
using UnityEngine.UI;

// Menú principal.
public class MainMenu : MonoBehaviour
{
    public Button playButton;
    public Button creditsButton;
    public Button quitButton;

    [Tooltip("Línea de controles de abajo. En móvil se cambia por la de los controles táctiles")]
    public Text helpText;

    void Start()
    {
        Music.Play(Sfx.Bank.musicMenu);
        playButton.onClick.AddListener(Play);
        creditsButton.onClick.AddListener(() => ScreenFader.Load(SceneNames.Credits));
        quitButton.onClick.AddListener(Application.Quit); // en el editor no hace nada

        if (helpText != null && TouchControls.Enabled)
            helpText.text = "Left stick move  ·  Right stick aim and fire  ·  ROLL barrel roll  ·  BOMB  ·  II pause";

#if UNITY_WEBGL && !UNITY_EDITOR
        // En el navegador no se puede cerrar la pestaña desde el juego: el botón sobra
        quitButton.gameObject.SetActive(false);
#endif
    }

    void Play()
    {
        GameSession.NewGame();
        ScreenFader.Load(SceneNames.Level);
    }
}
