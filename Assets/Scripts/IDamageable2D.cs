using UnityEngine;

public interface IDamageable2D
{
    bool IsDead { get; }
    Transform TargetTransform { get; }
    void TakeDamage(int amount, Vector2 hitDirection);
}
