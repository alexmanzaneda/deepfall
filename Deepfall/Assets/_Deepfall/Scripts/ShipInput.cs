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
    // En pantalla no hay gatillo: basta con desplazar un poco el joystick derecho para disparar.
    const float TouchFireThreshold = 0.25f;

    // Grupos de bindings. En modo táctil solo se escucha el grupo del mando, que es el que
    // imitan los controles en pantalla. Así un toque no cuenta también como clic de ratón.
    const string KeyboardMouse = "KeyboardMouse";
    const string Gamepad = "Gamepad";

    static InputAction move, aimStick, fire, bomb, roll, menu;

    // Qué se usó por última vez para apuntar. Con el ratón la retícula sigue al cursor;
    // con el stick, la retícula se coloca alrededor de la nave.
    // En modo táctil siempre se apunta con el joystick.
    public static bool AimingWithStick => TouchMode || aimingWithStick;
    static bool aimingWithStick;

    // Lo activa TouchControls cuando el juego corre en un móvil.
    public static bool TouchMode { get; private set; }

    // ---------- lo que leen los demás scripts ----------

    // Movimiento de la nave, de (-1,-1) a (1,1).
    public static Vector2 Move => Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);

    // Stick derecho, de (-1,-1) a (1,1). En reposo vale (0,0).
    public static Vector2 AimStick => aimStick.ReadValue<Vector2>();

    // Se mantiene mientras se quiere disparar en ráfaga.
    public static bool FireHeld =>
        fire.IsPressed() ||
        (AimingWithStick && AimStick.magnitude >= (TouchMode ? TouchFireThreshold : StickFireThreshold));

    // Solo en el frame en que se pulsa: un toque = una bomba, un toque = un barrel roll.
    public static bool BombPressed => bomb.WasPressedThisFrame();
    public static bool RollPressed => roll.WasPressedThisFrame();
    public static bool MenuPressed => menu.WasPressedThisFrame();

    // bindingMask filtra los bindings de una acción: con la máscara puesta, solo cuentan los que
    // son del grupo indicado. Sin máscara (null) cuentan todos.
    public static void SetTouchMode(bool on)
    {
        TouchMode = on;
        InputBinding? mask = on ? InputBinding.MaskByGroup(Gamepad) : (InputBinding?)null;
        foreach (var action in All()) action.bindingMask = mask;
    }

    // ---------- creación de las acciones ----------

    // RuntimeInitializeOnLoadMethod hace que Unity llame a estos métodos solos al arrancar.
    //
    // Reset va en SubsystemRegistration, el momento más temprano: el proyecto tiene desactivada
    // la recarga del dominio al dar a Play, así que en el editor lo de la partida anterior
    // seguiría vivo si no lo borráramos.
    //
    // Init va después, en BeforeSceneLoad. En una build, el Input System se pone en marcha en
    // SubsystemRegistration: si creáramos ahí las acciones, podrían quedar enganchadas a un
    // Input System que aún no está listo y no reaccionarían a nada. En el editor no se nota,
    // porque allí el Input System ya está funcionando antes de dar a Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        // En una build no hay partida anterior (move es null) y no hay que tocar el Input System aún
        if (move == null) return;
        InputSystem.onAfterUpdate -= WatchMouse;
        DisposeAll();
        move = aimStick = fire = bomb = roll = menu = null;
        aimingWithStick = false;
        TouchMode = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {

        // Cada acción puede tener varios "bindings": los controles que la activan.
        // <Gamepad>/... vale para cualquier mando (Xbox, PlayStation...) y para los táctiles.
        // WithGroup / el tercer parámetro de With dicen a qué grupo pertenece cada binding.
        move = new InputAction("Move", InputActionType.Value);
        move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w", KeyboardMouse)
            .With("Down", "<Keyboard>/s", KeyboardMouse)
            .With("Left", "<Keyboard>/a", KeyboardMouse)
            .With("Right", "<Keyboard>/d", KeyboardMouse);
        move.AddBinding("<Gamepad>/leftStick").WithGroup(Gamepad);
        move.AddBinding("<Gamepad>/dpad").WithGroup(Gamepad);

        // El procesador "stickDeadzone" ignora los movimientos muy pequeños: los sticks reales
        // nunca vuelven exactamente al centro y la retícula temblaría.
        aimStick = new InputAction("AimStick", InputActionType.Value);
        aimStick.AddBinding("<Gamepad>/rightStick", processors: "stickDeadzone").WithGroup(Gamepad);

        // Button: acciones de pulsar y soltar. Mantener el láser = mantener el botón.
        fire = Button("Fire", "<Mouse>/leftButton", "<Gamepad>/rightTrigger");
        bomb = Button("Bomb", "<Mouse>/rightButton", "<Gamepad>/rightShoulder", "<Gamepad>/buttonEast"); // B / círculo
        roll = Button("Roll", "<Keyboard>/space", "<Gamepad>/leftShoulder", "<Gamepad>/buttonSouth");   // A / equis
        menu = Button("Menu", "<Keyboard>/escape", "<Gamepad>/start");

        foreach (var action in All()) action.Enable();

        // Cambio de modo de apuntado: gana el último que se haya tocado.
        aimStick.performed += _ => aimingWithStick = true;
        InputSystem.onAfterUpdate += WatchMouse;
    }

    // Si el ratón se mueve o hace clic, volvemos a apuntar con él.
    static void WatchMouse()
    {
        var mouse = Mouse.current;
        if (mouse == null || !aimingWithStick || TouchMode) return;
        if (mouse.delta.ReadValue().sqrMagnitude > 4f || mouse.leftButton.wasPressedThisFrame)
            aimingWithStick = false;
    }

    // Acción de botón: el primer binding es de teclado o ratón y el resto, del mando.
    static InputAction Button(string name, string keyboardMouse, params string[] gamepad)
    {
        var action = new InputAction(name, InputActionType.Button);
        action.AddBinding(keyboardMouse).WithGroup(KeyboardMouse);
        foreach (var path in gamepad) action.AddBinding(path).WithGroup(Gamepad);
        return action;
    }

    static InputAction[] All() => new[] { move, aimStick, fire, bomb, roll, menu };

    static void DisposeAll()
    {
        foreach (var action in All()) action?.Dispose();
    }
}
