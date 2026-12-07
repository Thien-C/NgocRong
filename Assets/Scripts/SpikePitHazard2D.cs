using UnityEngine;

public class SpikePitHazard2D : MonoBehaviour
{
    [SerializeField] private int spikeDamage = 18;
    [SerializeField] private Vector3 safeRecoveryPoint = new Vector3(-16.0f, -4.4f, 0f);
    [SerializeField] private float triggerCooldown = 0.8f;

    private float nextTriggerTime;

    public void Configure(Vector3 recoveryPoint)
    {
        safeRecoveryPoint = recoveryPoint;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryTrigger(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryTrigger(other);
    }

    private void TryTrigger(Collider2D other)
    {
        if (Time.time < nextTriggerTime || other == null)
            return;

        PlayerHealth2D health = other.GetComponentInParent<PlayerHealth2D>();
        if (health == null || health.IsDead)
            return;

        nextTriggerTime = Time.time + triggerCooldown;
        health.TakeDamage(spikeDamage);

        if (!health.IsDead)
        {
            PlayerStats2D stats = health.GetComponent<PlayerStats2D>();
            Transform playerTf = health.transform;
            Vector3 recoveryPoint = stats != null ? stats.RespawnPosition : safeRecoveryPoint;
            playerTf.position = recoveryPoint;
            Rigidbody2D rb = playerTf.GetComponent<Rigidbody2D>();
            if (rb != null)
                rb.linearVelocity = Vector2.zero;
            FloatingText2D.Spawn(recoveryPoint + Vector3.up * 1.1f, "Cẩn thận gai nhọn!",
                new Color(1f, 0.65f, 0.3f, 1f), 20);
        }
    }
}
