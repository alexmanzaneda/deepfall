// Contrato: "a esto se le puede hacer daño".
// El láser (y las bombas) no necesitan saber si han dado a una medusa o al boss:
// solo preguntan si lo que han tocado es IDamageable y le aplican el daño.
public interface IDamageable
{
    void TakeDamage(int amount);
}
