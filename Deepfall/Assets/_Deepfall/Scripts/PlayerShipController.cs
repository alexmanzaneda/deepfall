using UnityEngine;
using UnityEngine.InputSystem;

// Mueve la nave con WASD dentro de un rectángulo alrededor del raíl.
// Trabaja con localPosition (posición relativa al padre, el Rail), así que
// la nave nunca se queda atrás aunque el raíl avance.
public class PlayerShipController : MonoBehaviour
{
    [Header("Movimiento")]
    [Tooltip("Velocidad máxima en X/Y, en unidades por segundo")]
    public float moveSpeed = 8f;

    [Tooltip("Lo rápido que la nave alcanza la velocidad deseada. Más bajo = más 'flotante'")]
    public float responsiveness = 5f;

    [Tooltip("Distancia máxima al centro del raíl: X = horizontal, Y = vertical")]
    public Vector2 limits = new Vector2(8f, 4.5f);

    [Header("Inclinación visual")]
    [Tooltip("Hijo con la parte visual de la nave. Se inclina él, no la nave entera, " +
             "para no pisar la rotación del apuntado (ShipAim)")]
    public Transform model;
    public float maxBankAngle = 30f;   // alabeo (rotación en Z) al moverse de lado
    public float maxPitchAngle = 15f;  // cabeceo (rotación en X) al subir o bajar

    // Lado hacia el que va la nave: 1 = derecha, -1 = izquierda. Lo usa el barrel roll.
    // Manda la tecla pulsada; si no hay ninguna, el último movimiento.
    public float Side => Mathf.Sign(input.x != 0f ? input.x : velocity.x);

    InputAction moveAction;
    Vector2 input;
    Vector2 velocity;
    BarrelRoll roll;

    void Awake()
    {
        roll = GetComponent<BarrelRoll>(); // null si la nave no lo lleva

        // Acción del Input System nuevo, creada por código.
        // Un "2DVector composite" combina cuatro teclas en un Vector2:
        // W = (0, 1), S = (0, -1), A = (-1, 0), D = (1, 0).
        moveAction = new InputAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
    }

    // Las acciones solo leen el teclado mientras están activadas.
    void OnEnable() => moveAction.Enable();
    void OnDisable() => moveAction.Disable();
    void OnDestroy() => moveAction.Dispose();

    void Update()
    {
        input = moveAction.ReadValue<Vector2>();

        // En vez de saltar de golpe a la velocidad deseada, nos acercamos poco a poco.
        // Esto da la sensación de inercia de un vehículo bajo el agua.
        Vector2 targetVelocity = input * moveSpeed;
        velocity = Vector2.Lerp(velocity, targetVelocity, responsiveness * Time.deltaTime);

        Vector3 pos = transform.localPosition;
        pos.x += velocity.x * Time.deltaTime;
        // El impulso del barrel roll se suma antes de aplicar los límites: no puede sacar la nave.
        if (roll != null) pos.x += roll.SideVelocity * Time.deltaTime;
        pos.y += velocity.y * Time.deltaTime;

        // Mathf.Clamp encierra el valor entre un mínimo y un máximo.
        // Si chocamos con el límite, anulamos esa velocidad para que la nave no
        // se quede inclinada contra la "pared".
        if (Mathf.Abs(pos.x) > limits.x) velocity.x = 0f;
        if (Mathf.Abs(pos.y) > limits.y) velocity.y = 0f;
        pos.x = Mathf.Clamp(pos.x, -limits.x, limits.x);
        pos.y = Mathf.Clamp(pos.y, -limits.y, limits.y);
        transform.localPosition = pos;

        // Inclinación según la velocidad (de -1 a 1 respecto a la máxima).
        // Rotar en Z positivo levanta el ala derecha: al ir a la derecha usamos el signo negativo.
        // Rotar en X positivo baja el morro: al subir usamos el signo negativo.
        float bank = -velocity.x / moveSpeed * maxBankAngle;
        float pitch = -velocity.y / moveSpeed * maxPitchAngle;
        // El giro del barrel roll se suma al alabeo. Quaternion.Euler aplica primero la rotación
        // en Z, así que la nave siempre gira sobre su propio eje, aunque esté cabeceando.
        if (roll != null) bank += roll.Angle;
        if (model != null)
            model.localRotation = Quaternion.Euler(pitch, 0f, bank);
    }
}
