using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Reglas de la partida: vidas, checkpoints, boss, pausa, victoria y derrota.
public class GameManager : MonoBehaviour
{
    enum State { Playing, Paused, Ended }

    public static GameManager Instance { get; private set; }
    public static bool IsPlaying => Instance != null && Instance.state == State.Playing;

    public RailMover rail;
    public PlayerHealth player;
    public Boss boss;
    public HUD hud;

    [Tooltip("Z del raíl en: inicio, checkpoint 1, checkpoint 2 y boss")]
    public float[] startPoints = { 0f, 320f, 640f, 950f };

    [Tooltip("Segundos que se ve la explosión antes de reaparecer o de acabar la partida")]
    public float deathDelay = 1.6f;

    [Tooltip("Segundos que se ve el mensaje de victoria antes de los créditos")]
    public float victoryDelay = 4f;

    [Tooltip("Multiplicador de la vida del boss según el nivel del láser al llegar: 1, 2 y 3")]
    public float[] bossHealthByLaser = { 1f, 1.4f, 2.2f };

    const int BossPoint = 3;

    State state;
    bool bossStarted;

    void Awake()
    {
        Instance = this;
        state = State.Playing;

        // Colocamos el raíl en el último checkpoint antes de que se dibuje el primer frame.
        Vector3 pos = rail.transform.position;
        pos.z = startPoints[GameSession.StartPoint];
        rail.transform.position = pos;
    }

    void Start()
    {
        Cursor.visible = false; // en la partida se ve la retícula, no el cursor
        Music.Play(Sfx.Bank.musicLevel); // si ya sonaba (reaparición), sigue por donde iba
    }

    void OnDestroy() => Cursor.visible = true;

    void Update()
    {
        ReadKeys();
        if (state == State.Playing) CheckProgress();
    }

    void ReadKeys()
    {
        // En vertical, la página tapa el juego con el aviso de girar el móvil: pausamos para que
        // la nave no siga sola mientras tanto. Al volver a horizontal se reanuda con el botón.
        if (state == State.Playing && TouchControls.Enabled && Screen.height > Screen.width) Pause();

        // Esc o Start del mando
        if (ShipInput.MenuPressed)
        {
            if (state == State.Playing) Pause();
            else if (state == State.Paused) Resume();
        }

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        // Teclas que pide el enunciado: 0 = inicio, 1 y 2 = checkpoints, 3 = boss
        if (keyboard.digit0Key.wasPressedThisFrame || keyboard.numpad0Key.wasPressedThisFrame) JumpTo(0);
        if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) JumpTo(1);
        if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) JumpTo(2);
        if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) JumpTo(BossPoint);
    }

    void CheckProgress()
    {
        float z = rail.transform.position.z;

        // ¿Hemos llegado al siguiente checkpoint?
        // El boss no es un checkpoint: si mueres contra él, vuelves al checkpoint 2.
        int next = GameSession.StartPoint + 1;
        if (next < BossPoint && z >= startPoints[next])
        {
            GameSession.StartPoint = next;
            GameSession.SaveHits();
            hud.ShowMessage("CHECKPOINT");
            Sfx.Play(Sfx.Bank.checkpoint, 1f, 0f);
        }

        if (!bossStarted && z >= startPoints[BossPoint]) StartBoss();
    }

    void StartBoss()
    {
        bossStarted = true;
        rail.enabled = false; // el raíl se para: el combate es en un sitio fijo
        // Con el láser mejorado se hace hasta 4 veces más daño. El boss aguanta algo más, pero menos
        // que esa diferencia: llegar con el láser al máximo tiene que seguir siendo una ventaja.
        boss.healthMultiplier = bossHealthByLaser[Mathf.Min(GameSession.LaserLevel, bossHealthByLaser.Length) - 1];
        boss.Activate(player.transform);
        hud.ShowBoss(boss.Health);
        hud.ShowMessage("WARNING!");
        Sfx.Play(Sfx.Bank.bossWarning, 1f, 0f);
        Music.Play(Sfx.Bank.musicBoss);
    }

    // Salta a un punto del nivel empezando una partida nueva desde ahí.
    public void JumpTo(int point)
    {
        GameSession.NewGame();
        GameSession.StartPoint = point;
        state = State.Ended;
        ScreenFader.Load(SceneNames.Level);
    }

    // ---------- pausa ----------

    void Pause()
    {
        state = State.Paused;
        Time.timeScale = 0f; // congela todo lo que depende de deltaTime y la física
        Cursor.visible = true;
        hud.ShowPause(true);
        Sfx.Play(Sfx.Bank.uiClick);
    }

    public void Resume()
    {
        state = State.Playing;
        Time.timeScale = 1f;
        Cursor.visible = false;
        hud.ShowPause(false);
        Sfx.Play(Sfx.Bank.uiClick); // también se sale con Esc o Start, sin pasar por el botón
    }

    public void Retry() => JumpTo(0);

    public void GoToMenu()
    {
        state = State.Ended;
        ScreenFader.Load(SceneNames.Menu);
    }

    // ---------- final ----------

    public void PlayerDied()
    {
        if (state == State.Ended) return;
        state = State.Ended;
        rail.enabled = false;
        GameSession.LoseLife();
        hud.Refresh();
        StartCoroutine(DeathRoutine());
    }

    IEnumerator DeathRoutine()
    {
        yield return new WaitForSeconds(deathDelay);

        if (GameSession.Lives > 0)
        {
            ScreenFader.Load(SceneNames.Level); // reaparece en GameSession.StartPoint
        }
        else
        {
            Cursor.visible = true;
            hud.ShowGameOver();
            Music.Play(null);
            Sfx.Play(Sfx.Bank.gameOver, 1f, 0f);
        }
    }

    public void Win()
    {
        // Si la nave ha muerto en el mismo instante que el boss, cuenta la muerte.
        if (state == State.Ended) return;
        state = State.Ended;
        CameraShake.Shake(0.8f, 1f);
        hud.ShowVictory();
        Music.Play(null);
        Sfx.Play(Sfx.Bank.victory, 1f, 0f);
        StartCoroutine(VictoryRoutine());
    }

    IEnumerator VictoryRoutine()
    {
        yield return new WaitForSeconds(victoryDelay);
        ScreenFader.Load(SceneNames.Credits);
    }
}
