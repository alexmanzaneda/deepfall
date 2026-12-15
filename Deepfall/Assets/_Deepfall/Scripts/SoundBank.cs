using UnityEngine;

// Lista con todos los sonidos del juego. Es un ScriptableObject: un asset que solo guarda datos.
// Así hay un único sitio donde cambiar un sonido, y no hay que asignarlo prefab por prefab.
//
// El asset está en Resources/SoundBank.asset y se usa con Sfx.Bank, por ejemplo:
//     Sfx.Play(Sfx.Bank.laser);
// CombatAudioBuilder lo rellena solo: cada campo coge el fichero Audio/<nombre del campo>.wav
public class SoundBank : ScriptableObject
{
    [Header("Nave")]
    public AudioClip laser;
    public AudioClip impact;
    public AudioClip shipHurt;
    public AudioClip shipExplosion;
    public AudioClip bombLaunch;
    public AudioClip bombExplosion;
    public AudioClip bombEmpty;
    public AudioClip barrelRoll;

    [Header("Enemigos y obstáculos")]
    public AudioClip enemyHurt;
    public AudioClip enemyDeath;
    public AudioClip enemyShoot;
    public AudioClip enemyRam;    // aviso: va a embestir
    public AudioClip enemyCharge; // se lanza
    public AudioClip obstacle;
    public AudioClip ventEruption;

    [Header("Ítems")]
    public AudioClip pickupShield;
    public AudioClip pickupLaser;
    public AudioClip pickupBomb;

    [Header("Boss")]
    public AudioClip bossWarning;
    public AudioClip bossRoar;
    public AudioClip bossAttack;
    public AudioClip bossPhase;
    public AudioClip bossArmor;   // disparo que rebota en la coraza
    public AudioClip bossDeath;

    [Header("Partida e interfaz")]
    public AudioClip checkpoint;
    public AudioClip gameOver;
    public AudioClip victory;
    public AudioClip uiClick;
    public AudioClip uiHover;

    [Header("Música")]
    public AudioClip musicMenu;
    public AudioClip musicLevel;
    public AudioClip musicBoss;
}
