using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Interfaz de la partida. Solo muestra datos: las reglas están en GameManager y PlayerHealth.
public class HUD : MonoBehaviour
{
    public PlayerHealth player;

    [Header("Datos")]
    public RectTransform shieldFill;
    public Text livesText;
    public Text bombsText;
    public RectTransform reticle;
    public Text messageText;

    [Header("Boss")]
    public GameObject bossPanel;
    public RectTransform bossFill;

    [Header("Pausa")]
    public GameObject pausePanel;
    public Button resumeButton;
    public Button pauseMenuButton;

    [Header("Final de partida")]
    public GameObject gameOverPanel;
    public Button retryButton;
    public Button gameOverMenuButton;
    public GameObject victoryPanel;

    const float BarSpeed = 6f;

    Health boss;
    float shieldShown = 1f;
    float bossShown = 1f;
    float messageUntil;

    void Awake()
    {
        bossPanel.SetActive(false);
        pausePanel.SetActive(false);
        gameOverPanel.SetActive(false);
        victoryPanel.SetActive(false);
        messageText.gameObject.SetActive(false);
    }

    void Start()
    {
        resumeButton.onClick.AddListener(GameManager.Instance.Resume);
        pauseMenuButton.onClick.AddListener(GameManager.Instance.GoToMenu);
        retryButton.onClick.AddListener(GameManager.Instance.Retry);
        gameOverMenuButton.onClick.AddListener(GameManager.Instance.GoToMenu);
        Refresh();
    }

    void Update()
    {
        // Las barras se acercan poco a poco a su valor: así se ve cuánto ha bajado con el golpe.
        shieldShown = Approach(shieldShown, (float)player.Shield / player.maxShield);
        SetBar(shieldFill, shieldShown);

        if (bossPanel.activeSelf)
        {
            float target = boss != null ? (float)boss.Current / boss.maxHealth : 0f;
            bossShown = Approach(bossShown, target);
            SetBar(bossFill, bossShown);
        }

        if (messageText.gameObject.activeSelf && Time.time >= messageUntil)
            messageText.gameObject.SetActive(false);

        reticle.gameObject.SetActive(GameManager.IsPlaying);
        if (Mouse.current != null)
            reticle.position = Mouse.current.position.ReadValue();
    }

    static float Approach(float current, float target) =>
        Mathf.Lerp(current, target, BarSpeed * Time.deltaTime);

    // La barra se encoge moviendo su ancla derecha: 0 = vacía, 1 = llena.
    static void SetBar(RectTransform fill, float ratio) =>
        fill.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);

    // Hay que llamarlo cuando cambian las vidas o las bombas.
    public void Refresh()
    {
        livesText.text = "VIDAS  " + GameSession.Lives;
        bombsText.text = "BOMBAS  " + GameSession.Bombs;
    }

    public void ShowMessage(string text, float seconds = 2f)
    {
        messageText.text = text;
        messageText.gameObject.SetActive(true);
        messageUntil = Time.time + seconds;
    }

    public void ShowBoss(Health bossHealth)
    {
        boss = bossHealth;
        bossPanel.SetActive(true);
    }

    public void ShowPause(bool visible) => pausePanel.SetActive(visible);
    public void ShowGameOver() => gameOverPanel.SetActive(true);
    public void ShowVictory() => victoryPanel.SetActive(true);
}
