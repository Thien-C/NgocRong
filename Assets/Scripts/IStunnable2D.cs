using UnityEngine;

public interface IStunnable2D
{
    bool IsDead { get; }
    Transform TargetTransform { get; }
    void Stun(float duration);
}
