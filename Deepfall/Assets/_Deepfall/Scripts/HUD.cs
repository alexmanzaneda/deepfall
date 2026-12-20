using UnityEngine;
using UnityEngine.UI;

// Interfaz de la partida. Solo muestra datos: las reglas están en GameManager y PlayerHealth.
public class HUD : MonoBehaviour
{
    public PlayerHealth player;

    // Los instrumentos pueden faltar (un HUD montado con una versión anterior del builder): por eso
    // todo lo de aquí se comprueba con null antes de usarlo. Un HUD incompleto no debe romper el juego.
    [Header("Panel de mandos")]
    public ArcGauge shieldGauge;
    public SegmentDisplay shieldDigits;
    [Tooltip("Pilotos de vida, de izquierda a derecha")]
    public Graphic[] lifeLights;
    public SegmentDisplay bombsDisplay;

    [Header("Placa de profundidad")]
    public SegmentDisplay depthDisplay;
    public SegmentDisplay hitsDisplay;
    [Tooltip("Metros al empezar el nivel y al llegar al boss")]
    public Vector2 depthRange = new Vector2(40f, 3200f);

    [Header("Colores")]
    public Color shieldColor = new Color(0.45f, 1f, 0.95f);
    public Color shieldLowColor = new Color(1f, 0.62f, 0.18f);
    public Color shieldCriticalColor = new Color(0.95f, 0.22f, 0.25f);
    public Color lightOnColor = new Color(1f, 0.62f, 0.18f);
    public Color lightOffColor = new Color(1f, 0.62f, 0.18f, 0.06f);

    [Header("Otros")]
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
    public Text victoryHitsText;

    const float BarSpeed = 6f;

    Health boss;
    ShipAim aim;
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
        aim = player.GetComponent<ShipAim>();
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
        UpdateShield();
        UpdateDepth();

        if (bossPanel.activeSelf)
        {
            float target = boss != null ? (float)boss.Current / boss.maxHealth : 0f;
            bossShown = Approach(bossShown, target);
            SetBar(bossFill, bossShown);
        }

        if (messageText.gameObject.activeSelf && Time.time >= messageUntil)
            messageText.gameObject.SetActive(false);

        reticle.gameObject.SetActive(GameManager.IsPlaying);
        // La posición la decide ShipAim: el cursor del ratón o el punto que marca el stick
        if (aim != null)
            reticle.position = aim.ScreenPoint;
    }

    static float Approach(float current, float target) =>
        Mathf.Lerp(current, target, BarSpeed * Time.deltaTime);

    // La barra se encoge moviendo su ancla derecha: 0 = vacía, 1 = llena.
    static void SetBar(RectTransform fill, float ratio) =>
        fill.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);

    // El arco sigue al valor mostrado (que baja poco a poco) y los dígitos, al real.
    // Por debajo de la mitad pasa a ámbar y por debajo del 25 % se pone rojo y parpadea.
    void UpdateShield()
    {
        float real = (float)player.Shield / player.maxShield;
        Color tint = shieldColor;
        if (real <= 0.25f)
        {
            bool bright = Mathf.Repeat(Time.unscaledTime * 3f, 1f) < 0.6f;
            tint = bright ? shieldCriticalColor : shieldCriticalColor * 0.45f;
        }
        else if (real <= 0.5f)
        {
            tint = shieldLowColor;
        }

        if (shieldGauge != null)
        {
            shieldGauge.Fill = shieldShown;
            shieldGauge.color = tint;
        }
        if (shieldDigits != null)
        {
            shieldDigits.Value = Mathf.RoundToInt(real * 100f);
            shieldDigits.color = tint;
        }
    }

    // La profundidad es solo decorado: el raíl va recto, pero cada bioma está más hondo.
    // Pasa la Z del raíl (de 0 a la zona del boss) a metros, entre depthRange.x y depthRange.y.
    void UpdateDepth()
    {
        var manager = GameManager.Instance;
        if (depthDisplay == null || manager == null || manager.rail == null) return;

        float bossZ = manager.startPoints[manager.startPoints.Length - 1];
        float progress = Mathf.Clamp01(manager.rail.transform.position.z / bossZ);
        depthDisplay.Value = Mathf.RoundToInt(Mathf.Lerp(depthRange.x, depthRange.y, progress));
    }

    // Hay que llamarlo cuando cambian las vidas, las bombas o los hits.
    // Comprobamos null porque un error aquí cortaría a quien llama (la muerte de un enemigo, una bomba...).
    public void Refresh()
    {
        if (lifeLights != null)
        {
            for (int i = 0; i < lifeLights.Length; i++)
                if (lifeLights[i] != null)
                    lifeLights[i].color = i < GameSession.Lives ? lightOnColor : lightOffColor;
        }
        if (bombsDisplay != null) bombsDisplay.Value = GameSession.Bombs;
        if (hitsDisplay != null) hitsDisplay.Value = GameSession.Hits;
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

    // Al abrir un panel se quita el mensaje que hubiera (nombre del bioma, CHECKPOINT...): si no,
    // se vería a través del panel y, en la pausa, no se iría nunca porque Time.time está parado.
    public void ShowPause(bool visible)
    {
        pausePanel.SetActive(visible);
        if (visible) messageText.gameObject.SetActive(false);
    }

    public void ShowGameOver()
    {
        messageText.gameObject.SetActive(false);
        gameOverPanel.SetActive(true);
    }

    public void ShowVictory()
    {
        messageText.gameObject.SetActive(false);
        if (victoryHitsText != null) victoryHitsText.text = "Enemies down: " + GameSession.Hits;
        victoryPanel.SetActive(true);
    }
}
