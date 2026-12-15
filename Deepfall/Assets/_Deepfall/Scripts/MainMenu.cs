using UnityEngine;
using UnityEngine.UI;

// Menú principal.
public class MainMenu : MonoBehaviour
{
    public Button playButton;
    public Button creditsButton;
    public Button quitButton;

    void Start()
    {
        Music.Play(Sfx.Bank.musicMenu);
        playButton.onClick.AddListener(Play);
        creditsButton.onClick.AddListener(() => ScreenFader.Load(SceneNames.Credits));
        quitButton.onClick.AddListener(Application.Quit); // en el editor no hace nada
    }

    void Play()
    {
        GameSession.NewGame();
        ScreenFader.Load(SceneNames.Level);
    }
}
