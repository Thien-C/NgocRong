using UnityEngine;

[RequireComponent(typeof(PlayerInputHandler2D))]
[RequireComponent(typeof(PlayerMovement2D))]
[RequireComponent(typeof(PlayerAnimator2D))]
[RequireComponent(typeof(PlayerCombat2D))]
[RequireComponent(typeof(PlayerHealth2D))]
[RequireComponent(typeof(PlayerStats2D))]
public class PlayerController2D : MonoBehaviour
{
    private PlayerInputHandler2D inputHandler;
    private PlayerMovement2D movement;
    private PlayerAnimator2D animator;
    private PlayerCombat2D combat;
    private PlayerHealth2D health;
    private PlayerStats2D stats;
    private Rigidbody2D body;
    private float stunnedUntil;

    public bool IsStunned => Time.time < stunnedUntil;

    private void Awake()
    {
        health = GetOrAdd<PlayerHealth2D>();
        stats = GetOrAdd<PlayerStats2D>();
        inputHandler = GetOrAdd<PlayerInputHandler2D>();
        movement = GetOrAdd<PlayerMovement2D>();
        animator = GetOrAdd<PlayerAnimator2D>();
        combat = GetOrAdd<PlayerCombat2D>();
        body = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        inputHandler.PollInput();

        if (health.IsDead)
        {
            movement.StopFlying();
            movement.SetMovementLocked(true);
            combat.UpdateKiCharge(false);
            if (inputHandler.RevivePressedThisFrame)
            {
                stats.ReviveAtSpawn();
                movement.SetMovementLocked(false);
            }
            return;
        }

        if (IsStunned)
        {
            movement.SetMovementLocked(true);
            movement.SetInput(0f, false, false);
            combat.UpdateKiCharge(false);
            animator.Tick(0f, movement.Grounded, movement.IsFlying, false);
            return;
        }

        if (stunnedUntil > 0f)
        {
            stunnedUntil = 0f;
            combat.SetStunLocked(false);
            movement.SetMovementLocked(false);
        }

        if (inputHandler.SenzuPressedThisFrame)
            stats.UseSenzuBean();

        if (inputHandler.ChargePressedThisFrame && !stats.IsEnergyRegenUnlocked)
            combat.NotifyLockedEnergyRegen();

        bool allowCharge = inputHandler.ChargeHeld && stats.IsEnergyRegenUnlocked && !combat.IsBusy && !movement.IsFlying;
        combat.UpdateKiCharge(allowCharge);

        if (!combat.IsBusy && !combat.IsChargingKi)
        {
            movement.SetMovementLocked(false);
            movement.SetInput(inputHandler.Horizontal, inputHandler.JumpPressedThisFrame, inputHandler.FlyHeld);

            if (inputHandler.ApeTransformPressedThisFrame)
                combat.TryTransformApe();
            else if (inputHandler.SolarFlarePressedThisFrame)
                combat.TryCastSolarFlare();
            else if (inputHandler.KamePressedThisFrame)
                combat.TryCastKamehameha(movement.FacingDirection);
            else if (inputHandler.AttackPressedThisFrame)
                combat.Attack(movement.FacingDirection);
        }

        animator.Tick(inputHandler.Horizontal, movement.Grounded, movement.IsFlying, combat.IsChargingKi);
    }

    public bool ApplyStun(float duration)
    {
        if (health == null)
            health = GetComponent<PlayerHealth2D>();
        if (health == null || health.IsDead || duration <= 0f || IsStunned)
            return false;

        stunnedUntil = Time.time + duration;
        if (combat != null)
            combat.CancelForStun();
        if (movement != null)
        {
            movement.StopFlying();
            movement.SetMovementLocked(true);
        }
        if (body != null)
            body.linearVelocity = Vector2.zero;
        return true;
    }

    private T GetOrAdd<T>() where T : Component
    {
        T component = GetComponent<T>();
        return component != null ? component : gameObject.AddComponent<T>();
    }
}
