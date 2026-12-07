using UnityEngine;

public class DamageOnCollision : MonoBehaviour
{
    [Min(0f)] public float damage = 1f;
    [Min(0f)] public float knockbackForce = 4f;
    [Min(0f)] public float knockbackDuration = 0.2f;
    public InimigoNavMesh enemy;
    private void Awake()
    {
        if (!enemy) enemy = GetComponentInParent<InimigoNavMesh>();
    }
    private void OnTriggerEnter(Collider other) { TryHit(other); }
    private void OnTriggerStay(Collider other) { TryHit(other); }
    private void TryHit(Collider other)
    {
        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (!health || !enemy || !enemy.CanAttack(health)) return;
        if (!health.TryTakeDamage(damage)) return;
        PlayerController controller = health.GetComponent<PlayerController>();
        if (controller)
        {
            Vector3 direction = health.transform.position - enemy.transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) direction = enemy.transform.forward;
            controller.ApplyKnockback(direction, knockbackForce, knockbackDuration);
        }
        enemy.OnAttackHit();
    }
}
