using UnityEngine;
using UnityEngine.UI;

// Pantalla de créditos. Se vuelve al menú con el botón, con Esc o con Start del mando.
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
        if (ShipInput.MenuPressed) GoToMenu();
    }

    void GoToMenu() => ScreenFader.Load(SceneNames.Menu);
}
