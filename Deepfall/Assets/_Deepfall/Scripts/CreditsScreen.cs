using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Pantalla de créditos. Se vuelve al menú con el botón o con Esc.
public class CreditsScreen : MonoBehaviour
{
    public Button menuButton;

    void Start()
    {
        menuButton.onClick.AddListener(GoToMenu);
        Music.Play(Sfx.Bank.musicMenu); // la misma que en el menú: entre los dos no se corta
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) GoToMenu();
    }

    void GoToMenu() => ScreenFader.Load(SceneNames.Menu);
}
