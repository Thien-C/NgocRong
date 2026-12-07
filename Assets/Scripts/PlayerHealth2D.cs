using System;
using System.Collections;
using UnityEngine;

public class PlayerHealth2D : MonoBehaviour
{
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private float invulnerabilityDuration = 0.45f;

    private int currentHealth;
    private float invulnerableUntil;
    private SpriteRenderer spriteRenderer;
    private Color originalColor = Color.white;
    private Coroutine flashRoutine;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead => currentHealth <= 0;
    public event Action<int, int> OnHealthChanged;
    public event Action OnDied;

    // Health-only probe objects can exist during editor diagnostics; gameplay systems
    // must always resolve the controlled player rather than an arbitrary health component.
    public static PlayerController2D FindController()
    {
        PlayerController2D[] controllers = FindObjectsByType<PlayerController2D>();
        foreach (PlayerController2D controller in controllers)
        {
            if (controller != null && (controller.gameObject.name == "Player" ||
                controller.gameObject.name.StartsWith("Player(") || controller.CompareTag("Player")))
                return controller;
        }
        return null;
    }

    public static PlayerHealth2D FindPlayer()
    {
        PlayerController2D controller = FindController();
        return controller != null ? controller.GetComponent<PlayerHealth2D>() : null;
    }

    private void Awake()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        currentHealth = maxHealth;
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void TakeDamage(int amount)
    {
        if (IsDead || amount <= 0 || Time.time < invulnerableUntil)
            return;

        invulnerableUntil = Time.time + invulnerabilityDuration;
        currentHealth = Mathf.Max(0, currentHealth - amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        FloatingText2D.Spawn(transform.position + Vector3.up * 0.95f, $"-{amount}",
            new Color(1f, 0.28f, 0.25f, 1f), 26);

        if (flashRoutine != null)
            StopCoroutine(flashRoutine);
        if (gameObject.activeInHierarchy)
            flashRoutine = StartCoroutine(PlayHitFlash());

        if (currentHealth <= 0)
        {
            GameAudio2D.Play(GameSfx2D.PlayerDeath, 0.9f);
            OnDied?.Invoke();
        }
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0)
            return;

        int before = currentHealth;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        if (currentHealth != before)
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void RestoreFull()
    {
        currentHealth = maxHealth;
        invulnerableUntil = Time.time + 0.5f;
        if (spriteRenderer != null)
            spriteRenderer.color = originalColor;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    private IEnumerator PlayHitFlash()
    {
        if (spriteRenderer != null)
            spriteRenderer.color = new Color(1f, 0.35f, 0.35f, 1f);
        yield return new WaitForSeconds(0.12f);
        if (spriteRenderer != null)
            spriteRenderer.color = originalColor;
        flashRoutine = null;
    }
}
