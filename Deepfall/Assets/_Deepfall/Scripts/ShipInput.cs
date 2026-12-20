using UnityEngine;
using UnityEngine.InputSystem;

// Único sitio del juego que sabe qué teclas, botones y sticks hay.
// El resto de scripts pregunta "¿se está moviendo?", "¿dispara?", "¿bomba?" y no le importa
// si la respuesta viene del teclado y el ratón, de un mando o de los controles táctiles
// (que imitan un mando, así que para este script son lo mismo).
//
// Es una clase estática: no va en ningún GameObject y existe durante toda la partida, también
// entre escenas. Las acciones se crean una vez al arrancar el juego.
public static class ShipInput
{
    // Cuánto hay que empujar el stick derecho para que dispare.
    // Por debajo solo se apunta: así se puede afinar la puntería sin gastar tiros.
    const float StickFireThreshold = 0.6f;

    static InputAction move, aimStick, fire, bomb, roll, menu;

    // Qué se usó por última vez para apuntar. Con el ratón la retícula sigue al cursor;
    // con el stick, la retícula se coloca alrededor de la nave.
    public static bool AimingWithStick { get; private set; }

    // ---------- lo que leen los demás scripts ----------

    // Movimiento de la nave, de (-1,-1) a (1,1).
    public static Vector2 Move => Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);

    // Stick derecho, de (-1,-1) a (1,1). En reposo vale (0,0).
    public static Vector2 AimStick => aimStick.ReadValue<Vector2>();

    // Se mantiene mientras se quiere disparar en ráfaga.
    public static bool FireHeld =>
        fire.IsPressed() || (AimingWithStick && AimStick.magnitude >= StickFireThreshold);

    // Solo en el frame en que se pulsa: un toque = una bomba, un toque = un barrel roll.
    public static bool BombPressed => bomb.WasPressedThisFrame();
    public static bool RollPressed => roll.WasPressedThisFrame();
    public static bool MenuPressed => menu.WasPressedThisFrame();

    // ---------- creación de las acciones ----------

    // RuntimeInitializeOnLoadMethod hace que Unity llame a este método solo al arrancar, sin que
    // nadie lo invoque. SubsystemRegistration es el momento más temprano: el proyecto tiene
    // desactivada la recarga del dominio al dar a Play, así que lo de la partida anterior
    // seguiría vivo si no lo rehiciéramos aquí.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init()
    {
        DisposeAll();

        // Cada acción puede tener varios "bindings": los controles que la activan.
        // <Gamepad>/... vale para cualquier mando (Xbox, PlayStation...) y para los táctiles.
        move = new InputAction("Move", InputActionType.Value);
        move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        move.AddBinding("<Gamepad>/leftStick");
        move.AddBinding("<Gamepad>/dpad");

        // El procesador "stickDeadzone" ignora los movimientos muy pequeños: los sticks reales
        // nunca vuelven exactamente al centro y la retícula temblaría.
        aimStick = new InputAction("AimStick", InputActionType.Value,
                                   "<Gamepad>/rightStick", processors: "stickDeadzone");

        // Button: acciones de pulsar y soltar. Mantener el láser = mantener el botón.
        fire = new InputAction("Fire", InputActionType.Button, "<Mouse>/leftButton");
        fire.AddBinding("<Gamepad>/rightTrigger");

        bomb = new InputAction("Bomb", InputActionType.Button, "<Mouse>/rightButton");
        bomb.AddBinding("<Gamepad>/rightShoulder");
        bomb.AddBinding("<Gamepad>/buttonEast");   // B en Xbox, círculo en PlayStation

        roll = new InputAction("Roll", InputActionType.Button, "<Keyboard>/space");
        roll.AddBinding("<Gamepad>/leftShoulder");
        roll.AddBinding("<Gamepad>/buttonSouth");  // A en Xbox, equis en PlayStation

        menu = new InputAction("Menu", InputActionType.Button, "<Keyboard>/escape");
        menu.AddBinding("<Gamepad>/start");

        foreach (var action in All()) action.Enable();

        // Cambio de modo de apuntado: gana el último que se haya tocado.
        aimStick.performed += _ => AimingWithStick = true;
        AimingWithStick = false;
        InputSystem.onAfterUpdate -= WatchMouse;
        InputSystem.onAfterUpdate += WatchMouse;
    }

    // Si el ratón se mueve o hace clic, volvemos a apuntar con él.
    static void WatchMouse()
    {
        var mouse = Mouse.current;
        if (mouse == null || !AimingWithStick) return;
        if (mouse.delta.ReadValue().sqrMagnitude > 4f || mouse.leftButton.wasPressedThisFrame)
            AimingWithStick = false;
    }

    static InputAction[] All() => new[] { move, aimStick, fire, bomb, roll, menu };

    static void DisposeAll()
    {
        foreach (var action in All()) action?.Dispose();
    }
}
