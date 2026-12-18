using UnityEngine;

// Gira sobre su eje Z sin parar: la hélice de la nave y las púas que lanza el erizo.
public class Propeller : MonoBehaviour
{
    [Tooltip("Grados por segundo")]
    public float speed = 900f;

    void Update() => transform.Rotate(0f, 0f, speed * Time.deltaTime);
}
